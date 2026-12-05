using System.Net;
using System.Net.Http.Json;
using Carpediem.Api.IntegrationTests.Infrastructure;
using Carpediem.Infrastructure.Engagement;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Events.Application.ChiefLeaderAppointments;
using Carpediem.Modules.Events.Application.ChiefLeaderResponses;
using Carpediem.Modules.Events.Application.Completion;
using Carpediem.Modules.Events.Application.Reschedule;
using Carpediem.Modules.Events.Domain.ChiefLeaderAssignments;
using Carpediem.Modules.Events.Domain.Events;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Modules.Staffing.Domain.TeamSelection;
using Carpediem.Modules.Staffing.Domain.Availability;
using Carpediem.Modules.Staffing.Application.DirectAssignment;
using Carpediem.Modules.Notifications.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Carpediem.Api.IntegrationTests.Events;

[Collection(nameof(SqlServerFixtureGroup))]
public sealed class PublishedOperationsTests(SqlServerFixture sqlServer)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompletionExpiresPendingSuccessorAndBlocksAcceptance(bool scheduled)
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        await using (var scope = harness.Factory.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IEventCompletionStore>();
            if (scheduled) Assert.Equal(1, await store.ProcessScheduledCompletionsAsync(DateTimeOffset.UtcNow.AddDays(30)));
            else await store.CompleteEventManuallyAsync(seed.EventId, seed.Version,
                harness.ActorUserId, Guid.NewGuid(), DateTimeOffset.UtcNow);
        }
        await using var check = harness.Factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        Assert.Equal(ChiefLeaderAssignmentStatus.Expired,
            (await db.ChiefLeaderAssignments.SingleAsync(a => a.Id == seed.OfferId)).Status);
        Assert.Equal(seed.Incumbent, (await db.ChiefLeaderAssignments.SingleAsync(a => a.Status == ChiefLeaderAssignmentStatus.Active)).ChiefLeaderUserId);
        var responses = check.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>();
        await Assert.ThrowsAsync<ChiefLeaderResponseConflictException>(() => responses.RespondAsync(
            seed.OfferId, seed.Successor, seed.OfferVersion, ChiefLeaderDecision.Accept,
            Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None));
        var nominations = check.ServiceProvider.GetRequiredService<IChiefLeaderAppointmentStore>();
        await Assert.ThrowsAsync<NotDraftException>(() => nominations.AppointAsync(seed.EventId,
            seed.Successor, harness.ActorUserId, Guid.NewGuid(), new byte[32], Guid.NewGuid(),
            DateTimeOffset.UtcNow, CancellationToken.None));
    }

    [Fact]
    public async Task AcceptanceTransfersAuthorityOnceAndKeepsRosterAndCycle()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        await using (var scope = harness.Factory.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>();
            await store.RespondAsync(seed.OfferId, seed.Successor, seed.OfferVersion,
                ChiefLeaderDecision.Accept, Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None);
            await store.RespondAsync(seed.OfferId, seed.Successor, seed.OfferVersion,
                ChiefLeaderDecision.Accept, Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None);
        }
        await using var check = harness.Factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        var accepted = await db.ChiefLeaderAssignments.SingleAsync(a => a.Status == ChiefLeaderAssignmentStatus.Active);
        Assert.Equal(seed.Successor, accepted.ChiefLeaderUserId);
        Assert.Equal(seed.Successor, accepted.AcceptedByUserId);
        Assert.Equal("Direct", accepted.AcceptanceSource);
        Assert.NotNull(accepted.AcceptedAt);
        Assert.False(seed.OfferVersion.SequenceEqual(accepted.RowVersion));
        Assert.Equal(1, await db.AuditLogs.CountAsync(a => a.Action == "ChiefLeaderAccepted"));
        Assert.Equal(ChiefLeaderAssignmentStatus.Superseded,
            (await db.ChiefLeaderAssignments.SingleAsync(a => a.ChiefLeaderUserId == seed.Incumbent)).Status);
        Assert.Equal(seed.CycleId, (await db.StaffingCycles.SingleAsync(c => c.IsCurrent)).Id);
        Assert.Equal(1, await db.TeamAssignments.CountAsync(a => a.Status == TeamAssignmentStatus.Active));
        Assert.Equal(1, await db.AuditLogs.CountAsync(a => a.Action == "ChiefLeaderHandoffAccepted"));
        var alerts = await db.InPlatformNotifications.Where(n =>
            n.NotificationType == InPlatformNotification.ChiefLeaderHandoffAcceptedType).ToArrayAsync();
        Assert.Equal(3, alerts.Length);
        Assert.Equal(new[] { seed.Incumbent, seed.Successor, harness.ActorUserId }.Order(),
            alerts.Select(n => n.RecipientUserId).Order());
        Assert.All(alerts, alert => Assert.True(alert.ContextPayload!.Length <= 500));
        Assert.All(alerts, alert => Assert.DoesNotContain("chief.", alert.ContextPayload));
        var authority = check.ServiceProvider.GetRequiredService<IActiveChiefLeaderLookup>();
        Assert.False(await authority.IsActiveChiefLeaderAsync(seed.EventId, seed.Incumbent, CancellationToken.None));
        Assert.True(await authority.IsActiveChiefLeaderAsync(seed.EventId, seed.Successor, CancellationToken.None));
        var persistedEvent = await db.Events.SingleAsync();
        Assert.False(seed.Version.SequenceEqual(persistedEvent.RowVersion));
    }

    [Fact]
    public async Task SuccessorCanFinishOutstandingRatingsAndPreservesOriginalAuthor()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        var outstandingLeader = await harness.SeedUserAsync("roster.outstanding", true, CarpediemRoles.Leader);
        var now = DateTimeOffset.UtcNow;
        Guid previouslyRatedLeader;
        await using (var scope = harness.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
            var roster = await db.TeamAssignments.SingleAsync();
            var item = await db.Events.AsNoTracking().SingleAsync();
            previouslyRatedLeader = roster.UserId;
            // Historic feedback can predate this release's handoff and uniqueness rules.
            db.EventFeedback.Add(EventFeedback.Create(seed.EventId, seed.Incumbent, roster.UserId,
                4, "Original review", now.AddDays(-1), true));
            db.TeamAssignments.Add(TeamAssignment.CreateDirectAssignment(seed.CycleId, seed.EventId,
                outstandingLeader, seed.Incumbent, item.StartDateTime, now, false, "Published"));
            await db.SaveChangesAsync();

            await scope.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>().RespondAsync(
                seed.OfferId, seed.Successor, seed.OfferVersion, ChiefLeaderDecision.Accept,
                Guid.NewGuid(), now, CancellationToken.None);
            var version = await db.Events.AsNoTracking().Select(row => row.RowVersion).SingleAsync();
            await scope.ServiceProvider.GetRequiredService<IEventCompletionStore>().CompleteEventManuallyAsync(
                seed.EventId, version, harness.ActorUserId, Guid.NewGuid(), now);
        }

        harness.Factory.ActorRole = CarpediemRoles.ChiefLeader;
        harness.Factory.ActorUserId = seed.Incumbent;
        Assert.Equal(HttpStatusCode.Forbidden, await SubmitRatingAsync(outstandingLeader));
        harness.Factory.ActorUserId = seed.Successor;
        var context = await harness.Client.GetFromJsonAsync<RatingContext>($"/api/events/{seed.EventId}/feedback/context");
        Assert.True(context!.CanRateLeaders);
        Assert.True(Assert.Single(context.Leaders, option => option.UserId == previouslyRatedLeader).AlreadyRated);
        Assert.False(Assert.Single(context.Leaders, option => option.UserId == outstandingLeader).AlreadyRated);
        Assert.Equal(HttpStatusCode.Conflict, await SubmitRatingAsync(previouslyRatedLeader));
        Assert.Equal(HttpStatusCode.Created, await SubmitRatingAsync(outstandingLeader));

        await using var verification = harness.Factory.Services.CreateAsyncScope();
        var feedback = await verification.ServiceProvider.GetRequiredService<CarpediemDbContext>().EventFeedback.ToListAsync();
        var original = Assert.Single(feedback, rating => rating.LeaderUserId == previouslyRatedLeader);
        Assert.Equal(seed.Incumbent, original.RaterUserId);
        Assert.Equal("Original review", original.Comment);
        Assert.Equal(seed.Successor, Assert.Single(feedback, rating => rating.LeaderUserId == outstandingLeader).RaterUserId);

        async Task<HttpStatusCode> SubmitRatingAsync(Guid leaderId)
        {
            var token = await harness.Client.GetFromJsonAsync<RatingAntiforgery>("/api/session/antiforgery");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/events/{seed.EventId}/feedback/leaders/{leaderId}")
            {
                Content = JsonContent.Create(new { rating = 5, comment = "Successor review" }),
            };
            request.Headers.Add("X-XSRF-TOKEN", token!.RequestToken);
            using var response = await harness.Client.SendAsync(request);
            return response.StatusCode;
        }
    }

    [Fact]
    public async Task SuccessorRosterPlacementPreventsActivation()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness, placeSuccessor: true);
        await using var scope = harness.Factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>();
        await Assert.ThrowsAsync<ActiveTeamAssignmentConflictException>(() => store.RespondAsync(
            seed.OfferId, seed.Successor, seed.OfferVersion, ChiefLeaderDecision.Accept,
            Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None));
        var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        db.ChangeTracker.Clear();
        Assert.Equal(seed.Incumbent, (await db.ChiefLeaderAssignments.SingleAsync(a => a.Status == ChiefLeaderAssignmentStatus.Active)).ChiefLeaderUserId);
    }

    [Fact]
    public async Task SameDayLogisticsPreservesAvailabilityRosterAndAuditsPrivateDetails()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        await using var scope = harness.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        var item = await db.Events.AsNoTracking().SingleAsync();
        var store = scope.ServiceProvider.GetRequiredService<IEventRescheduleStore>();
        var result = await store.RescheduleEventAsync(seed.EventId, item.StartDateTime.AddMinutes(10),
            item.EndDateTime.AddMinutes(10), "Synthetic pickup update", seed.Version, harness.ActorUserId,
            Guid.NewGuid(), CancellationToken.None, "New hall", "Meet at north gate");
        Assert.True(result.RosterPreserved);
        Assert.Equal(seed.CycleId, result.ActiveStaffingCycleId);
        Assert.Equal("Meet at north gate", result.PickupDetails);
        Assert.Equal(1, await db.TeamAssignments.CountAsync(a => a.Status == TeamAssignmentStatus.Active));
        Assert.Equal(1, await db.StaffingCycles.CountAsync());
        Assert.Equal(AvailabilityResponseType.Available, (await db.AvailabilityResponses.SingleAsync()).Response);
        Assert.Contains("north gate", (await db.AuditLogs.SingleAsync(a => a.Action == "EventLogisticsUpdated")).NewValue);
        Assert.Equal(3, result.NotificationsDispatched);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentCompletionAndAcceptanceHaveOneRecordedOrder(bool scheduled)
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        var accept = Task.Run(async () =>
        {
            await using var scope = harness.Factory.Services.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>().RespondAsync(
                    seed.OfferId, seed.Successor, seed.OfferVersion, ChiefLeaderDecision.Accept,
                    Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None);
                return true;
            }
            catch (ChiefLeaderResponseConflictException) { return false; }
        });
        var complete = Task.Run(async () =>
        {
            await using var scope = harness.Factory.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IEventCompletionStore>();
            if (scheduled) await store.ProcessScheduledCompletionsAsync(DateTimeOffset.UtcNow.AddDays(30));
            else
            {
                try { await store.CompleteEventManuallyAsync(seed.EventId, seed.Version, harness.ActorUserId,
                    Guid.NewGuid(), DateTimeOffset.UtcNow); }
                catch (DbUpdateConcurrencyException)
                {
                    var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
                    db.ChangeTracker.Clear();
                    var current = await db.Events.AsNoTracking().SingleAsync();
                    await store.CompleteEventManuallyAsync(seed.EventId, current.RowVersion, harness.ActorUserId,
                        Guid.NewGuid(), DateTimeOffset.UtcNow);
                }
            }
        });
        await Task.WhenAll(accept, complete);
        await using var check = harness.Factory.Services.CreateAsyncScope();
        var database = check.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        Assert.Equal(EventStatus.Completed, (await database.Events.SingleAsync()).Status);
        var chief = await database.ChiefLeaderAssignments.SingleAsync(a => a.Status == ChiefLeaderAssignmentStatus.Active);
        Assert.Equal(await accept ? seed.Successor : seed.Incumbent, chief.ChiefLeaderUserId);
        Assert.Equal(0, await database.ChiefLeaderAssignments.CountAsync(a => a.Status == ChiefLeaderAssignmentStatus.Pending));
        Assert.Equal(1, await database.AuditLogs.CountAsync(a => a.Action == "EventCompleted"));
    }

    [Fact]
    public async Task ConcurrentPlacementAndAcceptanceCannotGiveSuccessorBothRoles()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer);
        var seed = await SeedAsync(harness);
        var accept = Task.Run(async () =>
        {
            await using var scope = harness.Factory.Services.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<IChiefLeaderResponseStore>().RespondAsync(
                    seed.OfferId, seed.Successor, seed.OfferVersion, ChiefLeaderDecision.Accept,
                    Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None);
                return true;
            }
            catch (ActiveTeamAssignmentConflictException) { return false; }
        });
        var place = Task.Run(async () =>
        {
            await using var scope = harness.Factory.Services.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<IDirectAssignmentStore>().DirectAssignLeaderAsync(
                    seed.EventId, seed.Successor, harness.ActorUserId, true);
                return true;
            }
            catch (ChiefLeaderExclusivityException) { return false; }
        });
        await Task.WhenAll(accept, place);
        Assert.NotEqual(await accept, await place);
        await using var check = harness.Factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        var chief = await db.ChiefLeaderAssignments.SingleAsync(a => a.Status == ChiefLeaderAssignmentStatus.Active);
        Assert.False(await db.TeamAssignments.AnyAsync(a => a.UserId == chief.ChiefLeaderUserId &&
            a.Status == TeamAssignmentStatus.Active));
    }

    private static async Task<Seed> SeedAsync(DraftApiTestHarness harness, bool placeSuccessor = false)
    {
        var incumbent = await harness.SeedUserAsync("chief.incumbent", true, CarpediemRoles.ChiefLeader);
        var successor = await harness.SeedUserAsync("chief.successor", true, CarpediemRoles.ChiefLeader, CarpediemRoles.Leader);
        var leader = await harness.SeedUserAsync("roster.leader", true, CarpediemRoles.Leader);
        await using var scope = harness.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        var now = DateTimeOffset.UtcNow;
        var start = new DateTimeOffset(now.AddDays(7).Date, TimeSpan.Zero).AddHours(9);
        var item = Event.CreateDraft("Synthetic event", start, start.AddHours(2), "Hall", null,
            harness.ActorUserId, now, DateOnly.FromDateTime(start.Date));
        item.AppointChiefLeader(incumbent, harness.ActorUserId, now).AcceptDirect(incumbent, now, false);
        item.Publish(harness.ActorUserId, now);
        var offer = item.AppointChiefLeader(successor, harness.ActorUserId, now);
        var cycle = item.StaffingCycles.Single();
        db.Events.Add(item);
        db.AvailabilityResponses.Add(AvailabilityResponse.Declare(cycle.Id, item.Id, leader,
            AvailabilityResponseType.Available, start, now, false, "Published"));
        db.TeamAssignments.Add(TeamAssignment.Create(cycle.Id, item.Id, placeSuccessor ? successor : leader,
            incumbent, start, now, "Available", false, "Published"));
        await db.SaveChangesAsync();
        return new Seed(item.Id, incumbent, successor, offer.Id, cycle.Id, item.RowVersion, offer.RowVersion);
    }

    private sealed record Seed(Guid EventId, Guid Incumbent, Guid Successor, Guid OfferId,
        Guid CycleId, byte[] Version, byte[] OfferVersion);
    private sealed record RatingContext(bool CanRateLeaders, RatingOption[] Leaders);
    private sealed record RatingOption(Guid UserId, bool AlreadyRated);
    private sealed record RatingAntiforgery(string RequestToken);
}
