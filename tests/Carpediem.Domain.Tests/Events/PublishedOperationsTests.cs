using Carpediem.Modules.Events.Domain.ChiefLeaderAssignments;
using Carpediem.Modules.Events.Domain.Events;

namespace Carpediem.Domain.Tests.Events;

public sealed class PublishedOperationsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(23, 24)] // UTC midnight changes; both remain on the same Cairo dates.
    [InlineData(9, 10)]
    public void SameCairoDatePairRetainsCycle(int hour, int nextHour)
    {
        var item = Published(new DateTimeOffset(2026, 10, 11, 0, 0, 0, TimeSpan.Zero).AddHours(hour));
        var cycle = Assert.Single(item.StaffingCycles);
        var result = item.Reschedule(item.StartDateTime.AddHours(nextHour - hour),
            item.EndDateTime.AddHours(nextHour - hour), Guid.NewGuid(), Now);
        Assert.Same(cycle, result);
        Assert.Single(item.StaffingCycles);
    }

    [Fact]
    public void ChangedCairoEndDateRotatesEvenWhenStartDateIsUnchanged()
    {
        var item = Published(new DateTimeOffset(2026, 10, 11, 18, 0, 0, TimeSpan.Zero));
        var cycle = item.Reschedule(item.StartDateTime, item.EndDateTime.AddHours(5), Guid.NewGuid(), Now);
        Assert.Equal(2, cycle.CycleNumber);
    }

    [Fact]
    public void PublishedOfferKeepsIncumbentUntilAcceptedAndCompletionExpiresIt()
    {
        var item = Published(Now.AddDays(10));
        var incumbent = Assert.Single(item.ChiefLeaderAssignments);
        var offer = item.AppointChiefLeader(Guid.NewGuid(), Guid.NewGuid(), Now);
        Assert.Equal(ChiefLeaderAssignmentStatus.Active, incumbent.Status);
        Assert.Equal(ChiefLeaderAssignmentStatus.Pending, offer.Status);
        item.Complete(Now.AddDays(11));
        Assert.Equal("Expired", offer.Status.ToString());
        Assert.Equal(ChiefLeaderAssignmentStatus.Active, incumbent.Status);
        Assert.Throws<NotDraftException>(() => item.AppointChiefLeader(Guid.NewGuid(), Guid.NewGuid(), Now));
    }

    [Fact]
    public void AcceptedSuccessorIsTheOnlyChiefAndSurvivesCompletion()
    {
        var item = Published(Now.AddDays(10));
        var incumbent = Assert.Single(item.ChiefLeaderAssignments);
        var successor = Guid.NewGuid();
        var offer = item.AppointChiefLeader(successor, Guid.NewGuid(), Now);
        item.AcceptChiefLeader(offer, successor, Now, false);
        Assert.Equal(ChiefLeaderAssignmentStatus.Superseded, incumbent.Status);
        Assert.Equal(successor, Assert.Single(item.ChiefLeaderAssignments,
            a => a.Status == ChiefLeaderAssignmentStatus.Active).ChiefLeaderUserId);
        item.Complete(Now.AddDays(11));
        Assert.Equal(ChiefLeaderAssignmentStatus.Active, offer.Status);
    }

    [Fact]
    public void RosterConflictLeavesIncumbentAndOfferUnchanged()
    {
        var item = Published(Now.AddDays(10));
        var incumbent = Assert.Single(item.ChiefLeaderAssignments);
        var successor = Guid.NewGuid();
        var offer = item.AppointChiefLeader(successor, Guid.NewGuid(), Now);
        Assert.Throws<ActiveTeamAssignmentConflictException>(() => item.AcceptChiefLeader(offer, successor, Now, true));
        Assert.Equal(ChiefLeaderAssignmentStatus.Active, incumbent.Status);
        Assert.Equal(ChiefLeaderAssignmentStatus.Pending, offer.Status);
    }

    private static Event Published(DateTimeOffset start)
    {
        var item = Event.CreateDraft("Synthetic event", start, start.AddHours(2), "Hall", null,
            Guid.NewGuid(), Now, DateOnly.FromDateTime(start.Date));
        var chief = Guid.NewGuid();
        item.AppointChiefLeader(chief, Guid.NewGuid(), Now).AcceptDirect(chief, Now, false);
        item.Publish(Guid.NewGuid(), Now);
        return item;
    }
}
