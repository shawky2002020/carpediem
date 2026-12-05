using Carpediem.Modules.Events.Domain.ChiefLeaderAssignments;
using Carpediem.Modules.Events.Domain.Events;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Modules.Staffing.Domain.TeamSelection;
using Microsoft.EntityFrameworkCore;

namespace Carpediem.Infrastructure.Persistence;

public static class EventStaffingAccess
{
    public static Task<StaffingContext?> GetChiefContextAsync(CarpediemDbContext db,
        Guid eventId, Guid chiefId, CancellationToken cancellationToken) =>
        (from item in db.Events.AsNoTracking()
         join cycle in db.StaffingCycles.AsNoTracking() on item.Id equals cycle.EventId
         join appointment in db.ChiefLeaderAssignments.AsNoTracking() on item.Id equals appointment.EventId
         where item.Id == eventId && item.Status == EventStatus.Published && cycle.IsCurrent &&
               appointment.Status == ChiefLeaderAssignmentStatus.Active && appointment.ChiefLeaderUserId == chiefId
         select new StaffingContext(cycle.Id, item.Title, item.StartDateTime)).SingleOrDefaultAsync(cancellationToken);

    public static Task<bool> IsCandidateAsync(CarpediemDbContext db, Guid cycleId,
        Guid chiefId, Guid leaderId, bool includeRoster, CancellationToken cancellationToken)
    {
        if (chiefId == leaderId) return Task.FromResult(false);
        return (from user in db.Users.AsNoTracking()
                join membership in db.UserRoles.AsNoTracking() on user.Id equals membership.UserId
                join role in db.Roles.AsNoTracking() on membership.RoleId equals role.Id
                let isOnRoster = db.TeamAssignments.Any(row => row.StaffingCycleId == cycleId &&
                    row.UserId == user.Id && row.Status == TeamAssignmentStatus.Active)
                where user.Id == leaderId && role.Name == CarpediemRoles.Leader &&
                      (includeRoster && isOnRoster || user.IsActive && user.UserName != null && !isOnRoster)
                select user.Id).AnyAsync(cancellationToken);
    }

    public sealed record StaffingContext(Guid CycleId, string EventTitle, DateTimeOffset Start);
}
