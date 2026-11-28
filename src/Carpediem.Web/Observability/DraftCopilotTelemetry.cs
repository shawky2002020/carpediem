using System.Diagnostics;

namespace Carpediem.Web.Observability;

public static partial class DraftCopilotTelemetry
{
    public const string SourceName = "Carpediem.Events.DraftCopilot";
    public static readonly ActivitySource Source = new(SourceName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Draft Copilot {Stage} {Outcome} correlation {CorrelationId} model {Model} prompt {PromptVersion} elapsedMs {ElapsedMs} issues {Issues} inputTokens {InputTokens} outputTokens {OutputTokens}")]
    public static partial void Proposal(ILogger logger, string stage, string outcome, Guid correlationId,
        string model, string promptVersion, long elapsedMs, int issues, int? inputTokens, int? outputTokens);

    [LoggerMessage(Level = LogLevel.Information, Message = "Draft Copilot submission {Stage} {Outcome} correlation {CorrelationId}")]
    public static partial void Submission(ILogger logger, string stage, string outcome, Guid correlationId);
}
