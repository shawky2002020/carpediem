using Carpediem.Infrastructure.Audit;
using Carpediem.Modules.Events.Domain.Events;
using Carpediem.Modules.Notifications.Domain;
using Carpediem.Modules.Staffing.Domain.Availability;
using Carpediem.Modules.Identity.Application;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Modules.Identity.Domain;
using Carpediem.Modules.Staffing.Domain.TeamSelection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Carpediem.Infrastructure.Persistence;

public sealed class EfLeaderHistoryStore(
    CarpediemDbContext db,
    UserManager<CarpediemUser> userManager) : ILeaderHistoryStore
{
    public async Task<LeaderHistoryResult?> GetOwnAsync(
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var actor = await userManager.FindByIdAsync(actorUserId.ToString());
        if (actor is null || !actor.IsActive || !await userManager.IsInRoleAsync(actor, CarpediemRoles.Leader))
        {
            throw new UnauthorizedAccessException("A Leader account is required to view this profile.");
        }

        return await BuildHistoryAsync(actor, ownProfile: true, includeIncidents: false, cancellationToken);
    }

    public async Task<LeaderHistoryResult?> GetLeaderAsync(
        Guid actorUserId, Guid leaderUserId, Guid? eventId, CancellationToken cancellationToken = default)
    {
        var leader = await ResolveLeaderAsync(actorUserId, leaderUserId, eventId, cancellationToken);
        return leader is null ? null : await BuildHistoryAsync(
            leader, ownProfile: actorUserId == leaderUserId, includeIncidents: true, cancellationToken);
    }

    public async Task<LeaderPhotoResult?> GetPhotoAsync(Guid actorUserId, Guid leaderUserId, Guid? eventId,
        CancellationToken cancellationToken = default)
    {
        if (await ResolveLeaderAsync(actorUserId, leaderUserId, eventId, cancellationToken) is null) return null;
        return await db.Set<ProfilePhoto>().AsNoTracking().Where(p => p.UserId == leaderUserId)
            .Select(p => new LeaderPhotoResult(p.Content, p.MediaType)).SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<CarpediemUser?> ResolveLeaderAsync(Guid actorUserId, Guid leaderUserId, Guid? eventId,
        CancellationToken cancellationToken)
    {
        var actor = await userManager.FindByIdAsync(actorUserId.ToString());
        if (actor is null || !actor.IsActive)
            throw new UnauthorizedAccessException("An active account is required to view Leader history.");

        if (!await userManager.IsInRoleAsync(actor, CarpediemRoles.Admin))
        {
            if (eventId is null || !await userManager.IsInRoleAsync(actor, CarpediemRoles.ChiefLeader))
                throw new UnauthorizedAccessException("An active Chief Leader event context is required.");
            var staffing = await EventStaffingAccess.GetChiefContextAsync(db, eventId.Value, actorUserId, cancellationToken);
            if (staffing is null)
                throw new UnauthorizedAccessException("An active Chief Leader event context is required.");
            if (!await EventStaffingAccess.IsCandidateAsync(db, staffing.CycleId, actorUserId, leaderUserId,
                    includeRoster: true, cancellationToken))
                return null;
        }

        var leader = await userManager.FindByIdAsync(leaderUserId.ToString());
        return leader is not null && await userManager.IsInRoleAsync(leader, CarpediemRoles.Leader) ? leader : null;
    }

    private async Task<LeaderHistoryResult> BuildHistoryAsync(
        CarpediemUser leader, bool ownProfile, bool includeIncidents, CancellationToken cancellationToken)
    {
        var assignments = await (
            from assignment in db.TeamAssignments.AsNoTracking()
            where assignment.UserId == leader.Id
            join eventItem in db.Events.AsNoTracking() on assignment.EventId equals eventItem.Id
            join cycle in db.StaffingCycles.AsNoTracking() on assignment.StaffingCycleId equals cycle.Id
            join outcome in db.AttendanceOutcomes.AsNoTracking()
                on assignment.Id equals outcome.TeamAssignmentId into outcomeGroup
            from outcome in outcomeGroup.DefaultIfEmpty()
            orderby cycle.EffectiveEventDate descending, assignment.AssignedAt descending
            select new
            {
                assignment.Id,
                assignment.EventId,
                EventTitle = eventItem.Title,
                cycle.CycleNumber,
                cycle.EffectiveEventDate,
                cycle.IsCurrent,
                assignment.Status,
                EventStatus = eventItem.Status,
                assignment.AssignedAt,
                assignment.CancelledAt,
                Outcome = outcome == null ? (Carpediem.Modules.Attendance.Domain.AttendanceOutcomeValue?)null : outcome.Outcome,
            }).ToListAsync(cancellationToken);

        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var selfCancelledIds = await db.AuditLogs.AsNoTracking()
            .Where(a => assignmentIds.Contains(a.ResourceId) &&
                a.ResourceType == "TeamAssignment" &&
                a.Action == "VolunteerSelfCancelled" &&
                a.Source == "VolunteerSelfCancellation")
            .Select(a => a.ResourceId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var selfCancelledSet = selfCancelledIds.ToHashSet();

        var entries = assignments.Select(a => new LeaderHistoryEntry(
            a.Id,
            a.EventId,
            a.EventTitle,
            a.CycleNumber,
            a.EffectiveEventDate,
            a.IsCurrent,
            a.Status.ToString(),
            a.AssignedAt,
            a.CancelledAt,
            a.Outcome?.ToString(),
            selfCancelledSet.Contains(a.Id))).ToList();

        var countedAttendance = assignments.Where(a => a.IsCurrent && a.EventStatus != EventStatus.Cancelled &&
            !selfCancelledSet.Contains(a.Id) && a.Status == TeamAssignmentStatus.Active).ToList();
        var attended = countedAttendance.Count(a => a.Outcome == Carpediem.Modules.Attendance.Domain.AttendanceOutcomeValue.Attended);
        var noShows = countedAttendance.Count(a => a.Outcome == Carpediem.Modules.Attendance.Domain.AttendanceOutcomeValue.NoShow);
        var selected = await db.AuditLogs.AsNoTracking().Where(a => assignmentIds.Contains(a.ResourceId) &&
                a.ResourceType == "TeamAssignment" && a.Action == "VolunteerSelected")
            .Select(a => a.ResourceId).Distinct().CountAsync(cancellationToken);
        var available = await db.AvailabilityResponses.AsNoTracking()
            .CountAsync(a => a.UserId == leader.Id && a.Response == AvailabilityResponseType.Available, cancellationToken);
        var announcements = await db.InPlatformNotifications.AsNoTracking()
            .Where(a => a.RecipientUserId == leader.Id && a.EventId != null &&
                a.NotificationType == InPlatformNotification.EventPublishedType)
            .Select(a => a.EventId).Distinct().CountAsync(cancellationToken);
        var invitations = await db.Set<PersonalEventInvitation>().AsNoTracking()
            .CountAsync(a => a.RecipientUserId == leader.Id, cancellationToken);
        var profile = await db.Set<LeaderProfile>().AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == leader.Id, cancellationToken);
        var joinedAt = profile?.JoinedAt ?? await db.AuditLogs.AsNoTracking()
            .Where(a => a.ResourceType == "User" && a.ResourceId == leader.Id && a.Action == AuditLog.AccountApproved)
            .MinAsync(a => (DateTimeOffset?)a.OccurredAt, cancellationToken);
        var roles = await userManager.GetRolesAsync(leader);
        var hasPhoto = await db.Set<ProfilePhoto>().AnyAsync(p => p.UserId == leader.Id, cancellationToken);
        var details = new LeaderProfileDetails(profile?.FullName, profile?.Phone ?? leader.PhoneNumber, leader.Email,
            roles.ToArray(), joinedAt, profile?.Location, profile?.Skills, profile?.Languages,
            profile?.School, profile?.SchoolNotApplicable ?? false, profile?.University,
            profile?.UniversityNotApplicable ?? false, hasPhoto);
        var latest = assignments.Where(a => a.IsCurrent && a.EventStatus == EventStatus.Completed &&
                a.Outcome == Carpediem.Modules.Attendance.Domain.AttendanceOutcomeValue.Attended)
            .Select(a => (DateOnly?)a.EffectiveEventDate).Max();
        var confirmed = assignments.Count(a => a.IsCurrent && a.EventStatus != EventStatus.Cancelled &&
            (a.Status == TeamAssignmentStatus.Active || selfCancelledSet.Contains(a.Id)));
        var activity = new LeaderActivityMetrics(announcements, invitations, available, selected, confirmed, latest,
            Rate(attended, attended + noShows), Rate(attended, attended + noShows + selfCancelledSet.Count));
        var ratings = ownProfile ? await (from rating in db.EventFeedback.AsNoTracking()
            join item in db.Events.AsNoTracking() on rating.EventId equals item.Id
            where rating.LeaderUserId == leader.Id && rating.Kind == "Leader"
            orderby rating.SubmittedAt descending, rating.Id
            select new ReceivedLeaderRating(rating.Id, item.Id, item.Title, rating.Rating,
                rating.ShareCommentWithLeader ? rating.Comment : null, rating.SubmittedAt)).ToListAsync(cancellationToken) : [];
        var incidents = includeIncidents ? await (from report in db.IncidentReports.AsNoTracking()
            join item in db.Events.AsNoTracking() on report.EventId equals item.Id
            where report.SubjectLeaderUserId == leader.Id && report.ReviewedAt != null
            orderby report.OccurredAt descending, report.Id
            select new ReviewedLeaderIncident(report.Id, item.Id, item.Title, report.Title, report.Description,
                report.OccurredAt, report.ReviewedAt!.Value)).ToListAsync(cancellationToken) : [];

        return new LeaderHistoryResult(leader.Id, leader.UserName ?? "Unknown", attended, noShows, selfCancelledSet.Count,
            entries, details, activity, ratings, incidents);
    }

    private static int? Rate(int numerator, int denominator) => denominator == 0
        ? null
        : (int)Math.Round(100m * numerator / denominator, MidpointRounding.AwayFromZero);
}
