namespace Carpediem.Infrastructure.Audit;

public sealed class AuditLog
{
    public const string RegistrationRequested = "AccountRegistrationRequested";
    public const string AccountApproved = "AccountApproved";
    public const string AccountDeactivated = "AccountDeactivated";
    public const string AccountRolesChanged = "AccountRolesChanged";

    private AuditLog() { }

    public Guid Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string ResourceType { get; private set; } = string.Empty;
    public Guid ResourceId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public string? MandatoryReason { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public string? PreviousValue { get; private set; }
    public string? NewValue { get; private set; }

    internal static AuditLog Create(
        Guid? actorUserId,
        string action,
        Guid resourceId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        string? previousValue,
        string? newValue,
        string resourceType = "Event",
        string source = "Direct",
        string? mandatoryReason = null) => new()
        {
            Id = Guid.NewGuid(),
            OccurredAt = occurredAt,
            ActorUserId = actorUserId,
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            CorrelationId = correlationId,
            Source = source,
            MandatoryReason = mandatoryReason,
            PreviousValue = previousValue,
            NewValue = newValue,
        };

    public static AuditLog EventInvitationSent(Guid invitationId, Guid chiefId, Guid recipientId, DateTimeOffset sentAt) =>
        Create(chiefId, "EventInvitationSent", invitationId, Guid.NewGuid(), sentAt,
            previousValue: null, newValue: recipientId.ToString(), resourceType: "PersonalEventInvitation");

    public static AuditLog EventPublished(
        Guid actorUserId,
        Guid eventId,
        Guid correlationId,
        DateTimeOffset occurredAt) =>
        Create(
            actorUserId,
            action: "EventPublished",
            resourceId: eventId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: "Draft",
            newValue: "Published",
            resourceType: "Event",
            source: "Direct");

    public static AuditLog AvailabilityDeclared(
        Guid availabilityResponseId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        string? previousValue,
        string newValue) =>
        Create(
            actorUserId,
            action: "AvailabilityDeclared",
            resourceId: availabilityResponseId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: previousValue,
            newValue: newValue,
            resourceType: "AvailabilityResponse",
            source: "Direct");

    public static AuditLog VolunteerSelected(
        Guid teamAssignmentId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        bool isAdminActor) =>
        Create(
            actorUserId,
            action: "VolunteerSelected",
            resourceId: teamAssignmentId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: null,
            newValue: "Active",
            resourceType: "TeamAssignment",
            source: isAdminActor ? "AdminSelection" : "Direct");

    public static AuditLog DirectLeaderAssignmentExecuted(
        Guid teamAssignmentId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        string priorAvailability,
        bool isAdminActor) =>
        Create(
            actorUserId,
            action: "DirectLeaderAssignmentExecuted",
            resourceId: teamAssignmentId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: priorAvailability,
            newValue: "Active",
            resourceType: "TeamAssignment",
            source: isAdminActor ? "AdminDirectDraft" : "ChiefLeaderDirectDraft");

    public static AuditLog VolunteerSelfCancelled(
        Guid teamAssignmentId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        string mandatoryReason,
        bool isAdminActor) =>
        Create(
            actorUserId,
            action: "VolunteerSelfCancelled",
            resourceId: teamAssignmentId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: "Active",
            newValue: "Cancelled",
            resourceType: "TeamAssignment",
            source: isAdminActor ? "AdminOverrideCancellation" : "VolunteerSelfCancellation",
            mandatoryReason: mandatoryReason);

    public static AuditLog ReplacementLeaderAssigned(
        Guid teamAssignmentId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        Guid? replacedAssignmentId,
        string? mandatoryReason,
        bool isAdminActor) =>
        Create(
            actorUserId,
            action: "ReplacementLeaderAssigned",
            resourceId: teamAssignmentId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: replacedAssignmentId?.ToString(),
            newValue: "Active",
            resourceType: "TeamAssignment",
            source: isAdminActor ? "AdminOverrideReplacement" : "ChiefLeaderReplacement",
            mandatoryReason: mandatoryReason ?? "Drafted as replacement leader");

    public static AuditLog EventRescheduled(
        Guid eventId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        DateTimeOffset previousStart,
        DateTimeOffset previousEnd,
        DateTimeOffset newStart,
        DateTimeOffset newEnd,
        string mandatoryReason) =>
        Create(
            actorUserId,
            action: "EventRescheduled",
            resourceId: eventId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: $"{previousStart:O}..{previousEnd:O}",
            newValue: $"{newStart:O}..{newEnd:O}",
            resourceType: "Event",
            source: "AdminReschedule",
            mandatoryReason: mandatoryReason);

    public static AuditLog EventCompleted(
        Guid eventId,
        Guid? actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        bool isManualCloseout) =>
        Create(
            actorUserId,
            action: "EventCompleted",
            resourceId: eventId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: "Published",
            newValue: "Completed",
            resourceType: "Event",
            source: isManualCloseout ? "AdminManualCloseout" : "SystemLifecycleWorker",
            mandatoryReason: isManualCloseout ? "Administrative closeout triggered" : "Scheduled event window concluded");

    public static AuditLog EventCancelled(
        Guid eventId, Guid actorUserId, Guid correlationId, DateTimeOffset occurredAt,
        string previousStatus, string mandatoryReason) =>
        Create(actorUserId, "EventCancelled", eventId, correlationId, occurredAt,
            previousStatus, "Cancelled", "Event", "AdminCancellation", mandatoryReason);

    public static AuditLog AttendanceFinalized(
        Guid eventId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        int attendedCount,
        int noShowCount) =>
        Create(
            actorUserId,
            action: "AttendanceFinalized",
            resourceId: eventId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: "Unrecorded",
            newValue: $"{{\"Attended\":{attendedCount},\"NoShow\":{noShowCount}}}",
            resourceType: "Event",
            source: "ChiefLeaderRollCall",
            mandatoryReason: null);

    public static AuditLog AttendanceCorrected(
        Guid attendanceOutcomeId,
        Guid actorUserId,
        Guid correlationId,
        DateTimeOffset occurredAt,
        string previousOutcome,
        string newOutcome,
        string mandatoryReason) =>
        Create(
            actorUserId,
            action: "AttendanceCorrected",
            resourceId: attendanceOutcomeId,
            correlationId: correlationId,
            occurredAt: occurredAt,
            previousValue: previousOutcome,
            newValue: newOutcome,
            resourceType: "AttendanceOutcome",
            source: "AdminOverride",
            mandatoryReason: mandatoryReason);

    public static AuditLog AccountChanged(
        Guid userId, Guid adminId, Guid correlationId, DateTimeOffset occurredAt,
        string action, string? previousValue, string? newValue) =>
        Create(adminId, action, userId, correlationId, occurredAt,
            previousValue, newValue, "User", "AdminAccountManagement");

    public static AuditLog SelfProfileChanged(Guid userId, DateTimeOffset occurredAt, string action, Guid version) =>
        Create(userId, action, userId, Guid.NewGuid(), occurredAt, null, version.ToString(), "User", "SelfProfile");

    public static AuditLog SyntheticDemoPhotoBackfilled(Guid userId, DateTimeOffset occurredAt, Guid version) =>
        Create(null, "SyntheticDemoPhotoBackfilled", userId, Guid.NewGuid(), occurredAt,
            null, version.ToString(), "User", "SyntheticDemoBackfill");

    public static AuditLog IncidentReviewed(Guid incidentId, Guid adminId, DateTimeOffset occurredAt) =>
        Create(adminId, "IncidentReviewed", incidentId, Guid.NewGuid(), occurredAt,
            "Pending", "Reviewed", "IncidentReport", "AdminReview");

    public static AuditLog AccountRegistrationRequested(Guid userId, DateTimeOffset occurredAt) =>
        Create(null, RegistrationRequested, userId, Guid.NewGuid(), occurredAt,
            null, "PendingApproval", "User", "PublicRegistration");

    public static AuditLog FeedbackSubmitted(Guid feedbackId, Guid actorId, DateTimeOffset occurredAt,
        string kind, int rating) =>
        Create(actorId, "FeedbackSubmitted", feedbackId, Guid.NewGuid(), occurredAt,
            null, $"{kind}:{rating}", "EventFeedback", "PostEventRating");

    public static AuditLog IncidentReported(Guid incidentId, Guid actorId, DateTimeOffset occurredAt) =>
        Create(actorId, "IncidentReported", incidentId, Guid.NewGuid(), occurredAt,
            null, "PendingReview", "IncidentReport", "EventReport");
}
