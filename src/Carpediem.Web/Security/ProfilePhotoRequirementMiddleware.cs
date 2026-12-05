using System.Security.Claims;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Domain;
using Carpediem.Web.Errors;
using Microsoft.EntityFrameworkCore;

namespace Carpediem.Web.Security;

public sealed class ProfilePhotoRequirementMiddleware(RequestDelegate next)
{
    public static bool IsEnforced(IConfiguration configuration, TimeProvider clock) =>
        clock.GetUtcNow() >= (configuration.GetValue<DateTimeOffset?>("ProfilePhotos:EnforceAfterUtc") ?? DateTimeOffset.MinValue);

    public async Task InvokeAsync(HttpContext context, CarpediemDbContext db, IConfiguration configuration, TimeProvider clock)
    {
        var path = context.Request.Path.Value ?? "";
        var setup = path is "/api/session/antiforgery" or "/api/session/login" or "/api/session/me" or "/api/session/logout"
            or "/api/profile/me/photo" or "/api/profile/me/details";
        if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) && !setup &&
            context.User.Identity?.IsAuthenticated == true && context.User.IsInRole("Leader") &&
            IsEnforced(configuration, clock) &&
            Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
            !await db.Set<ProfilePhoto>().AnyAsync(x => x.UserId == id, context.RequestAborted))
        {
            await ApiProblemDetailsService.Problem(context, 403, "profile_photo_required",
                "Add your profile photo before continuing.").ExecuteAsync(context);
            return;
        }
        await next(context);
    }
}
