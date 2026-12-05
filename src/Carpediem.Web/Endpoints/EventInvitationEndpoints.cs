using System.Text.Encodings.Web;
using System.Text.Json;
using Carpediem.Infrastructure.Audit;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Modules.Notifications.Domain;
using Carpediem.Modules.Staffing.Domain.TeamSelection;
using Carpediem.Web.Errors;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace Carpediem.Web.Endpoints;

public static class EventInvitationEndpoints
{
    private static readonly JsonSerializerOptions NotificationJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    public static void MapEventInvitationEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/events/{eventId:guid}/invitations/{leaderId:guid}", SendAsync)
            .WithName("SendPersonalEventInvitation")
            .WithTags("Team Selection")
            .RequireAuthorization(AuthorizationPolicies.RequireChiefLeader)
            .WithMetadata(new RequireAntiforgeryTokenAttribute())
            .Produces<InvitationResponse>(201)
            .Produces<InvitationResponse>(200)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409);

    private static async Task<IResult> SendAsync(Guid eventId, Guid leaderId, HttpContext context,
        IAntiforgery antiforgery, CarpediemDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (!EngagementAccess.Actor(context, out var chiefId))
            return ApiProblemDetailsService.Problem(context, 401, "unauthenticated", "Sign in is required.");
        try { await antiforgery.ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException)
        {
            return ApiProblemDetailsService.Problem(context, 400, "antiforgery_failed", "The request could not be verified.");
        }

        return await db.Database.CreateExecutionStrategy().ExecuteAsync<IResult>(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await EventOperationGate.AcquireAsync(db, eventId, cancellationToken);
            var staffing = await EventStaffingAccess.GetChiefContextAsync(db, eventId, chiefId, cancellationToken);
            if (staffing is null)
                return ApiProblemDetailsService.Problem(context, 403, "invitation_forbidden", "Only the assigned Chief can invite Leaders to this event.");
            var invitations = db.Set<PersonalEventInvitation>();
            var existing = await invitations.AsNoTracking().SingleOrDefaultAsync(item =>
                item.StaffingCycleId == staffing.CycleId && item.RecipientUserId == leaderId, cancellationToken);
            if (existing is not null)
                return Results.Ok(new InvitationResponse(existing.Id, existing.SentAt));

            var now = clock.GetUtcNow();
            if (staffing.Start <= now)
                return ApiProblemDetailsService.Problem(context, 409, "staffing_window_closed", "This event has started.");
            if (!await EventStaffingAccess.IsCandidateAsync(db, staffing.CycleId, chiefId, leaderId,
                    includeRoster: false, cancellationToken))
                return ApiProblemDetailsService.Problem(context, 404, "invitation_candidate_not_found", "This Leader is not an eligible candidate.");
            var invitation = new PersonalEventInvitation(Guid.NewGuid(), eventId, staffing.CycleId, leaderId, chiefId, now);
            invitations.Add(invitation);
            db.InPlatformNotifications.Add(InPlatformNotification.PersonalEventInvitation(
                leaderId, eventId, now, JsonSerializer.Serialize(new { eventTitle = staffing.EventTitle }, NotificationJson)));
            db.AuditLogs.Add(AuditLog.EventInvitationSent(invitation.Id, chiefId, leaderId, now));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/events/{eventId}/invitations/{leaderId}", new InvitationResponse(invitation.Id, invitation.SentAt));
        });
    }

    private sealed record InvitationResponse(Guid Id, DateTimeOffset SentAt);
}
