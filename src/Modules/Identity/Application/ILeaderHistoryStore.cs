namespace Carpediem.Modules.Identity.Application;

public interface ILeaderHistoryStore
{
    Task<LeaderHistoryResult?> GetOwnAsync(Guid actorUserId, CancellationToken cancellationToken = default);

    Task<LeaderHistoryResult?> GetLeaderAsync(
        Guid actorUserId,
        Guid leaderUserId,
        Guid? eventId,
        CancellationToken cancellationToken = default);

    Task<LeaderPhotoResult?> GetPhotoAsync(Guid actorUserId, Guid leaderUserId, Guid? eventId,
        CancellationToken cancellationToken = default);
}

public sealed record LeaderHistoryResult(
    Guid UserId,
    string UserName,
    int EventsAttended,
    int NoShows,
    int SelfCancellations,
    IReadOnlyList<LeaderHistoryEntry> Events,
    LeaderProfileDetails? Profile = null,
    LeaderActivityMetrics? Activity = null,
    IReadOnlyList<ReceivedLeaderRating>? Ratings = null,
    IReadOnlyList<ReviewedLeaderIncident>? ReviewedIncidents = null);

public sealed record LeaderProfileDetails(string? FullName, string? Phone, string? Email,
    IReadOnlyList<string> Roles, DateTimeOffset? JoinedAt, string? Location, string? Skills, string? Languages,
    string? School, bool SchoolNotApplicable, string? University, bool UniversityNotApplicable, bool HasPhoto);

public sealed record LeaderActivityMetrics(int Announcements, int Invitations, int TimesAvailable, int TimesSelected,
    int ConfirmedPlacements, DateOnly? LastEventDate, int? AttendanceRate, int? CommitmentRate);

public sealed record ReceivedLeaderRating(Guid Id, Guid EventId, string EventTitle, int Rating,
    string? SharedComment, DateTimeOffset SubmittedAt);

public sealed record ReviewedLeaderIncident(Guid Id, Guid EventId, string EventTitle, string Title,
    string Description, DateTimeOffset OccurredAt, DateTimeOffset ReviewedAt);

public sealed record LeaderPhotoResult(byte[] Content, string MediaType);

public sealed record LeaderHistoryEntry(
    Guid AssignmentId,
    Guid EventId,
    string EventTitle,
    int StaffingCycleNumber,
    DateOnly EffectiveEventDate,
    bool IsCurrentCycle,
    string AssignmentStatus,
    DateTimeOffset AssignedAt,
    DateTimeOffset? CancelledAt,
    string? AttendanceOutcome,
    bool SelfCancelled);
