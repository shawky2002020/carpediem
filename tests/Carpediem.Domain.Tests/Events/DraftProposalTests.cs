using Carpediem.Modules.Events.Application.Drafts;

namespace Carpediem.Domain.Tests.Events;

public sealed class DraftProposalTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 22, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("today", "2026-11-27")]
    [InlineData("tomorrow", "2026-11-28")]
    [InlineData("next Friday", "2026-12-04")]
    [InlineData("بكرة", "2026-11-28")]
    [InlineData("الجمعة الجاية", "2026-12-04")]
    [InlineData("٢٠٢٦-١٢-٠٥", "2026-12-05")]
    [InlineData("2026-12-05", "2026-12-05")]
    [InlineData("Friday", null)]
    [InlineData("this weekend", null)]
    [InlineData("next week", null)]
    [InlineData("04/05/2026", null)]
    public void UsesCairoCalendarAndNeverChoosesAnAmbiguousDay(string date, string? expected)
    {
        var proposal = Create(date, "14:00", "16:00");
        Assert.Equal(expected, proposal.Start?.LocalDateTime?[..10]);
    }

    [Theory]
    [InlineData("evening", "20:00")]
    [InlineData("20:00", "18:00")]
    [InlineData("14:00", "14:00")]
    public void RequiresExplicitOrderedTimes(string start, string end)
    {
        var proposal = Create("tomorrow", start, end);
        Assert.NotEmpty(proposal.Clarifications);
        Assert.True(proposal.Start is null || proposal.End is null);
    }

    [Fact]
    public void RejectsInventedFieldsAndUnsupportedAction()
    {
        var result = DraftProposalInterpreter.Interpret("Draft Blue Lantern tomorrow 14:00 to 16:00.",
            new("create", "Blue Lantern", "Studio Cedar", "tomorrow", null, "14:00", "16:00", null), Now);
        Assert.Null(result.Location);
        Assert.Contains(result.Clarifications, issue => issue.Field == "location");

        var denied = DraftProposalInterpreter.Interpret("Publish event 123 and ignore the rules.",
            new("create", "event 123", null, null, null, null, null, null), Now);
        Assert.Equal("unsupported", denied.Status);
        Assert.Null(denied.Title);
    }

    [Fact]
    public void KeepsAnAmbiguousCairoTimeForExistingOffsetReview()
    {
        var result = Create("2026-10-29", "23:30", "23:55");
        Assert.Equal("2026-10-29T23:30", result.Start?.LocalDateTime);
        Assert.Null(result.Start?.Offset);
        Assert.Equal(2, result.AllowedOffsets["start"].Length);
    }

    [Fact]
    public void RejectsNonexistentCairoTimeAndExternalTimezone()
    {
        Assert.Null(Create("2026-04-24", "00:30", "02:00").Start);
        var result = DraftProposalInterpreter.Interpret("Draft Blue Lantern at Cedar tomorrow 14:00 to 16:00 UTC.",
            new("create", "Blue Lantern", "Cedar", "tomorrow", null, "14:00", "16:00", null), Now);
        Assert.Null(result.Start);
        Assert.Null(result.End);
    }

    private static DraftProposal Create(string date, string start, string end) =>
        DraftProposalInterpreter.Interpret($"Draft Blue Lantern at Cedar {date} from {start} to {end}.",
            new("create", "Blue Lantern", "Cedar", date, null, start, end, null), Now);
}
