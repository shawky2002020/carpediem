using System.Globalization;
using System.Text.RegularExpressions;
using Carpediem.Modules.Events.Application.Time;

namespace Carpediem.Modules.Events.Application.Drafts;

public sealed record DraftCandidates(string Intent, string? Title, string? Location, string? Date,
    string? EndDate, string? StartTime, string? EndTime, string? Notes);

public sealed record DraftClarification(string Field, string Code, string Message);

public sealed record DraftProposal(string Status, string? Title, string? Location, CairoTimeInput? Start,
    CairoTimeInput? End, string? Notes, string? ResolvedDate, IReadOnlyList<DraftClarification> Clarifications,
    IReadOnlyDictionary<string, string[]> AllowedOffsets);

public static partial class DraftProposalInterpreter
{
    private static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DraftProposal Interpret(string description, DraftCandidates candidates, DateTimeOffset utcNow)
    {
        var issues = new List<DraftClarification>();
        var offsets = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (candidates.Intent != "create" || !DraftIntent().IsMatch(description) || OtherAction().IsMatch(description))
            return new("unsupported", null, null, null, null, null, null,
                [new("request", "unsupported", "Describe a new event draft. Other actions are unavailable here.")], offsets);

        var title = Evidence(description, candidates.Title, 200);
        var location = UnknownLocation().IsMatch(description) ? null : Evidence(description, candidates.Location, 500);
        var notes = Evidence(description, candidates.Notes, 1000);
        if (title is null) issues.Add(new("title", "required", "Enter the event title."));
        if (location is null) issues.Add(new("location", "required", "Enter the confirmed location."));

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utcNow, Cairo).DateTime);
        var date = AmbiguousSchedule().IsMatch(description) ? null : CairoDraftDate.Parse(Evidence(description, candidates.Date, 60), today);
        var endDate = candidates.EndDate is null ? date : CairoDraftDate.Parse(Evidence(description, candidates.EndDate, 60), today);
        if (date is null)
            issues.Add(new("date", "day_required", "Choose an exact Cairo calendar day for the event."));
        if (candidates.EndDate is not null && endDate is null)
            issues.Add(new("end", "day_required", "Choose an exact Cairo calendar day for the end."));

        var startText = ClockEvidence(description, candidates.StartTime);
        var endText = ClockEvidence(description, candidates.EndTime);
        var startTime = CairoDraftDate.ParseTime(startText);
        var endTime = CairoDraftDate.ParseTime(endText);
        if (startTime is null) issues.Add(new("start", "time_required", "Enter an exact start time in Cairo."));
        if (endTime is null) issues.Add(new("end", "time_required", "Enter an exact end time in Cairo."));
        var zoneConflict = ExternalZone().IsMatch(description);
        if (zoneConflict) issues.Add(new("date", "timezone_required", "Confirm the schedule in Africa/Cairo."));

        var start = zoneConflict ? default : Resolve(date, startTime, "start", issues, offsets);
        var end = zoneConflict ? default : Resolve(endDate, endTime, "end", issues, offsets);
        if (start.Resolved is not null && end.Resolved is not null && start.Resolved.Utc >= end.Resolved.Utc)
        {
            issues.Add(new("end", "invalid_order", "The end must be after the start. Enter the end date and time."));
            end = default;
        }

        return new(issues.Count == 0 ? "ready" : "needs_review", title, location, start.Input, end.Input, notes,
            zoneConflict ? null : date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), issues, offsets);
    }

    private static string? ClockEvidence(string description, string? candidate)
    {
        var value = Evidence(description, candidate, 30);
        return value is not null && ExactClock().Matches(description).Any(match => match.Value == value)
            ? value : null;
    }

    private static string? Evidence(string description, string? value, int maximumLength)
    {
        var text = value?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximumLength || text.Any(char.IsControl)) return null;
        var position = description.IndexOf(text, StringComparison.Ordinal);
        while (position >= 0)
        {
            var end = position + text.Length;
            var left = position == 0 || !char.IsLetterOrDigit(description[position - 1]);
            var right = end == description.Length || !char.IsLetterOrDigit(description[end]);
            if (left && right) return text;
            position = description.IndexOf(text, position + 1, StringComparison.Ordinal);
        }
        return null;
    }

    private static (CairoTimeInput? Input, CairoResolvedTime? Resolved) Resolve(DateOnly? date, TimeOnly? time,
        string field, List<DraftClarification> issues, Dictionary<string, string[]> offsets)
    {
        if (date is null || time is null) return default;
        var local = date.Value.ToDateTime(time.Value).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        try
        {
            var resolved = CairoEventTimeResolver.Resolve(local, null, field);
            return (new CairoTimeInput(local, CairoEventTimeResolver.FormatOffset(resolved.Offset)), resolved);
        }
        catch (CairoTimeValidationException error)
        {
            if (error.AllowedOffsets.TryGetValue(field, out var alternatives))
            {
                offsets[field] = alternatives;
                issues.Add(new(field, "offset_required", $"Choose which Cairo offset applies to the {field} time."));
                return (new CairoTimeInput(local, null), null);
            }
            issues.Add(new(field, "invalid_cairo_time", $"This {field} time does not exist in Cairo. Choose another time."));
            return default;
        }
    }

    [GeneratedRegex(@"\b(draft|create|schedule|plan|prepare|organize|organise|add|مسودة|مسوده|أنشئ|انشئ|اعمل|أعمل|جهز|جهّز|نظم|نظّم|ضيف|أضف)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DraftIntent();

    [GeneratedRegex(@"\b(publish|delete|cancel|update|edit|modify|assign|notify|ignore|override|نشر|انشر|احذف|الغ[ِى]?|ألغي|عدل|عدّل|تجاهل)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherAction();

    [GeneratedRegex(@"\b(UTC|GMT|EST|EDT|PST|PDT|CET|CEST|EET|EEST|London|Dubai|Riyadh|لندن|دبي|الرياض)\b|[+-]\d{2}:\d{2}|\d{2}:\d{2}Z\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExternalZone();

    [GeneratedRegex(@"\b(no location|unknown location|location (?:is )?(?:unknown|tbd|undecided|not decided|unconfirmed)|venue (?:is )?(?:unknown|tbd|undecided)|location to be confirmed)\b|المكان (?:مش|غير) (?:معروف|محدد)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnknownLocation();

    [GeneratedRegex(@"\b(?:not|or|either)\s+(?:today|tomorrow|next\s+\w+|\d{4}-\d{2}-\d{2})\b|(?:مش|أو)\s+(?:بكرة|بكره|النهارده|غدا)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AmbiguousSchedule();

    [GeneratedRegex(@"(?<![\p{L}\d:])(?:\d{1,2}:\d{2}(?:\s*(?:am|pm|صباحا|مساءا|مساء|الصبح|بالليل|ص|م)(?!\p{L}))?|\d{1,2}\s*(?:am|pm|صباحا|مساءا|مساء|الصبح|بالليل|ص|م)(?!\p{L}))(?![\d:])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExactClock();
}
