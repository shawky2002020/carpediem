using System.Security.Claims;
using Carpediem.Infrastructure.Audit;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Domain;
using Carpediem.Web.Errors;
using Carpediem.Web.Profiles;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace Carpediem.Web.Endpoints;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/profile/me").WithTags("Profile").RequireAuthorization();
        group.MapGet("/details", DetailsAsync).WithName("GetOwnProfileDetails").Produces<ProfileDetails>();
        group.MapPut("/details", UpdateAsync).WithName("UpdateOwnProfileDetails")
            .Produces<ProfileDetails>()
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
        group.MapGet("/photo", PhotoAsync).WithName("GetOwnProfilePhoto").Produces(200, contentType: "image/jpeg");
        group.MapPut("/photo", UpdatePhotoAsync).WithName("UpdateOwnProfilePhoto")
            .Accepts<PhotoUpload>("multipart/form-data")
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
        return endpoints;
    }

    private static async Task<IResult> DetailsAsync(HttpContext context, CarpediemDbContext db)
    {
        var user = await CurrentUserAsync(context, db);
        if (user is null) return Denied(context);
        var profile = await db.Set<LeaderProfile>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id);
        var photoVersion = await db.Set<ProfilePhoto>().Where(x => x.UserId == user.Id).Select(x => (Guid?)x.Version).SingleOrDefaultAsync();
        context.Response.Headers.CacheControl = "private, no-store";
        return Results.Ok(new ProfileDetails(user.Id, user.Email ?? "", profile?.FullName ?? "", profile?.Phone ?? "",
            profile?.Location ?? "", profile?.School, profile?.SchoolNotApplicable ?? false, profile?.University,
            profile?.UniversityNotApplicable ?? false, profile?.Skills ?? "", profile?.Languages ?? "", profile?.JoinedAt,
            profile?.Version ?? Guid.Empty, photoVersion ?? Guid.Empty));
    }

    private static async Task<IResult> UpdateAsync(ProfileInput input, HttpContext context, CarpediemDbContext db, IAntiforgery antiforgery, TimeProvider clock)
    {
        if (!await ValidTokenAsync(context, antiforgery)) return BadToken(context);
        var user = await CurrentUserAsync(context, db);
        if (user is null || !context.User.IsInRole("Leader")) return Denied(context);
        if (input is null || !input.IsValid) return ApiProblemDetailsService.Problem(context, 400, "invalid_profile", "Complete all personal fields and applicable education details.");
        var profile = await db.Set<LeaderProfile>().SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (!Matches(context, profile?.Version ?? Guid.Empty)) return Conflict(context);
        if (profile is null)
        {
            profile = new LeaderProfile { UserId = user.Id };
            db.Set<LeaderProfile>().Add(profile);
        }
        input.Apply(profile);
        db.AuditLogs.Add(AuditLog.SelfProfileChanged(user.Id, clock.GetUtcNow(), "ProfileUpdated", profile.Version));
        try { await db.SaveChangesAsync(context.RequestAborted); }
        catch (DbUpdateException) { return Conflict(context); }
        return await DetailsAsync(context, db);
    }

    private static async Task<IResult> PhotoAsync(HttpContext context, CarpediemDbContext db)
    {
        var user = await CurrentUserAsync(context, db);
        if (user is null) return Denied(context);
        var photo = await db.Set<ProfilePhoto>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id);
        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return photo is null ? ApiProblemDetailsService.Problem(context, 404, "photo_not_found", "No profile photo has been added.")
            : Results.File(photo.Content, photo.MediaType);
    }

    private static async Task<IResult> UpdatePhotoAsync(HttpContext context, CarpediemDbContext db, IAntiforgery antiforgery, TimeProvider clock)
    {
        if (!await ValidTokenAsync(context, antiforgery)) return BadToken(context);
        var user = await CurrentUserAsync(context, db);
        if (user is null) return Denied(context);
        if (!context.Request.HasFormContentType) return ApiProblemDetailsService.Problem(context, 400, "invalid_photo", "Choose a photo to upload.");
        NormalizedPhoto image;
        try
        {
            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            image = await ProfilePhotoNormalizer.NormalizeAsync(form.Files.GetFile("photo"), context.RequestAborted);
        }
        catch (InvalidDataException) { return ApiProblemDetailsService.Problem(context, 400, "invalid_photo", "Choose a valid JPEG, PNG, or WebP photo up to 3 MB and 16 million pixels."); }
        var photo = await db.Set<ProfilePhoto>().SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (!Matches(context, photo?.Version ?? Guid.Empty)) return Conflict(context);
        if (photo is null) { photo = new ProfilePhoto { UserId = user.Id }; db.Set<ProfilePhoto>().Add(photo); }
        photo.Content = image.Content; photo.MediaType = image.MediaType; photo.Width = image.Width; photo.Height = image.Height;
        photo.UpdatedAt = clock.GetUtcNow(); photo.Version = Guid.NewGuid();
        db.AuditLogs.Add(AuditLog.SelfProfileChanged(user.Id, clock.GetUtcNow(), "ProfilePhotoUpdated", photo.Version));
        try { await db.SaveChangesAsync(context.RequestAborted); }
        catch (DbUpdateException) { return Conflict(context); }
        return Results.Ok(new { photo.Version });
    }

    private static async Task<CarpediemUser?> CurrentUserAsync(HttpContext context, CarpediemDbContext db) =>
        Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? await db.Users.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, context.RequestAborted) : null;
    private static bool Matches(HttpContext context, Guid version) => context.Request.Headers.IfMatch.ToString() == $"\"{version}\"";
    private static async Task<bool> ValidTokenAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (context.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false }) return false;
        try { await antiforgery.ValidateRequestAsync(context); return true; }
        catch (AntiforgeryValidationException) { return false; }
    }
    private static IResult BadToken(HttpContext context) => ApiProblemDetailsService.Problem(context, 400, "antiforgery_failed", "The request could not be verified.");
    private static IResult Denied(HttpContext context) => ApiProblemDetailsService.Problem(context, 403, "profile_forbidden", "This profile is not available.");
    private static IResult Conflict(HttpContext context) => ApiProblemDetailsService.Problem(context, 409, "profile_conflict", "Your profile changed. Reload it before saving again.");
    public sealed record ProfileDetails(Guid UserId, string Email, string FullName, string Phone, string Location,
        string? School, bool SchoolNotApplicable, string? University, bool UniversityNotApplicable,
        string Skills, string Languages, DateTimeOffset? JoinedAt, Guid Version, Guid PhotoVersion);
    public sealed record PhotoUpload(IFormFile Photo);
}
