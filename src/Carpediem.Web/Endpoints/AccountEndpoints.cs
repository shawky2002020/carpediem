using System.Security.Cryptography;
using System.Text;
using System.Security.Claims;
using Carpediem.Infrastructure.Audit;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Modules.Identity.Domain;
using Carpediem.Web.Errors;
using Carpediem.Web.Profiles;
using Carpediem.Web.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Carpediem.Web.Endpoints;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/accounts/register", RegisterAsync)
            .WithTags("Accounts")
            .WithName("RegisterLeader")
            .Accepts<RegistrationForm>("multipart/form-data", "application/json")
            .RequireRateLimiting("public-registration")
            .WithMetadata(new RequireAntiforgeryTokenAttribute())
            .Produces(202);

        var admin = endpoints.MapGroup("/api/admin/accounts")
            .WithTags("Account Administration")
            .RequireAuthorization(AuthorizationPolicies.RequireAdmin);
        admin.MapGet("/", AccountQueries.ListAsync).WithName("ListAccounts")
            .Produces<AccountQueries.AccountPage>(200);
        admin.MapGet("/{userId:guid}", AccountQueries.DetailAsync).WithName("GetAccount")
            .Produces<AccountQueries.AccountDetail>(200);
        admin.MapPost("/{userId:guid}/approve", ApproveAsync)
            .WithName("ApproveAccount")
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
        admin.MapPost("/{userId:guid}/deactivate", DeactivateAsync)
            .WithName("DeactivateAccount")
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
        admin.MapPut("/{userId:guid}/roles", SetRolesAsync)
            .WithName("SetAccountRoles")
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(
        HttpContext context, IAntiforgery antiforgery,
        UserManager<CarpediemUser> users, RoleManager<IdentityRole<Guid>> roles,
        CarpediemDbContext db, TimeProvider clock, IConfiguration configuration)
    {
        if (!await ValidAntiforgeryAsync(context, antiforgery)) return BadAntiforgery(context);
        RegisterRequest? request;
        ProfileInput? profile = null;
        NormalizedPhoto? photo = null;
        if (context.Request.HasFormContentType)
        {
            try
            {
                var form = await context.Request.ReadFormAsync(context.RequestAborted);
                request = new(form["userName"].ToString(), form["email"].ToString(), form["password"].ToString());
                profile = ProfileInput.FromForm(form);
                if (!profile.IsValid) return ApiProblemDetailsService.Problem(context, 400, "invalid_profile", "Complete your full name, phone, location, skills, languages, and applicable education details.");
                photo = await ProfilePhotoNormalizer.NormalizeAsync(form.Files.GetFile("photo"), context.RequestAborted);
            }
            catch (InvalidDataException) { return ApiProblemDetailsService.Problem(context, 400, "invalid_photo", "Choose a valid JPEG, PNG, or WebP photo up to 3 MB and 16 million pixels."); }
        }
        else if (configuration.GetValue<bool>("ProfilePhotos:AllowLegacyRegistration") && !ProfilePhotoRequirementMiddleware.IsEnforced(configuration, clock))
            request = await context.Request.ReadFromJsonAsync<RegisterRequest>(context.RequestAborted);
        else return ApiProblemDetailsService.Problem(context, 400, "invalid_registration", "Submit all profile details and a photo using multipart form data.");
        if (request is null || string.IsNullOrWhiteSpace(request.UserName) ||
            string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return ApiProblemDetailsService.Problem(context, 400, "invalid_registration", "Username, email, and password are required.");
        var userName = request.UserName.Trim();
        var email = request.Email.Trim();
        if (userName.Length > 100 || email.Length > 256)
            return ApiProblemDetailsService.Problem(context, 400, "invalid_registration", "Registration details are too long.");
        if (userName.Any(character => !char.IsAsciiLetterOrDigit(character) &&
            character is not ('-' or '.' or '_' or '@' or '+')))
            return ApiProblemDetailsService.Problem(context, 400, "invalid_registration",
                "Registration details did not meet account requirements.");

        if (!await roles.RoleExistsAsync(CarpediemRoles.Leader))
        {
            var roleResult = await roles.CreateAsync(new IdentityRole<Guid>(CarpediemRoles.Leader));
            if (!roleResult.Succeeded && !await roles.RoleExistsAsync(CarpediemRoles.Leader))
                return ApiProblemDetailsService.Problem(context, 503, "registration_unavailable", "Registration is temporarily unavailable.");
        }

        try
        {
            var nameResource = RegistrationResource("name", users.NormalizeName(userName) ?? userName);
            var emailResource = RegistrationResource("email", users.NormalizeEmail(email) ?? email);
            return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    DECLARE @lock int;
                    EXEC @lock = sys.sp_getapplock @Resource={nameResource}, @LockMode='Exclusive',
                        @LockOwner='Transaction', @LockTimeout=15000;
                    IF @lock < 0 THROW 51000, 'Could not lock registration.', 1;
                    EXEC @lock = sys.sp_getapplock @Resource={emailResource}, @LockMode='Exclusive',
                        @LockOwner='Transaction', @LockTimeout=15000;
                    IF @lock < 0 THROW 51000, 'Could not lock registration.', 1;
                    """, context.RequestAborted);
                var user = new CarpediemUser
                {
                    Id = Guid.NewGuid(), UserName = userName, Email = email,
                    IsActive = false, EmailConfirmed = false,
                };
                var created = await users.CreateAsync(user, request.Password);
                if (!created.Succeeded)
                {
                    if (created.Errors.All(error => error.Code is "DuplicateUserName" or "DuplicateEmail"))
                        return RegistrationAccepted();
                    return ApiProblemDetailsService.Problem(context, 400, "invalid_registration",
                        "Registration details did not meet account requirements.");
                }
                var assigned = await users.AddToRoleAsync(user, CarpediemRoles.Leader);
                if (!assigned.Succeeded)
                    return ApiProblemDetailsService.Problem(context, 503, "registration_unavailable", "Registration is temporarily unavailable.");
                if (profile is not null && photo is not null)
                {
                    var registrationProfile = new LeaderProfile { UserId = user.Id };
                    profile.Apply(registrationProfile);
                    db.Set<LeaderProfile>().Add(registrationProfile);
                    db.Set<ProfilePhoto>().Add(new ProfilePhoto { UserId = user.Id, Content = photo.Content,
                        MediaType = photo.MediaType, Width = photo.Width, Height = photo.Height, UpdatedAt = clock.GetUtcNow() });
                }
                db.AuditLogs.Add(AuditLog.AccountRegistrationRequested(user.Id, clock.GetUtcNow()));
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return RegistrationAccepted();
            });
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Concurrent valid retries preserve the first atomic registration and its generic response.
            return RegistrationAccepted();
        }
    }

    private static string RegistrationResource(string field, string identifier) =>
        "carpediem:registration:" + field + ":" +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identifier)));

    private static Task<IResult> ApproveAsync(
        Guid userId, HttpContext context, IAntiforgery antiforgery,
        UserManager<CarpediemUser> users, CarpediemDbContext db, TimeProvider clock) =>
        ChangeActiveAsync(userId, true, context, antiforgery, users, db, clock);

    private static Task<IResult> DeactivateAsync(
        Guid userId, HttpContext context, IAntiforgery antiforgery,
        UserManager<CarpediemUser> users, CarpediemDbContext db, TimeProvider clock) =>
        ChangeActiveAsync(userId, false, context, antiforgery, users, db, clock);

    private static async Task<IResult> ChangeActiveAsync(
        Guid userId, bool active, HttpContext context, IAntiforgery antiforgery,
        UserManager<CarpediemUser> users, CarpediemDbContext db, TimeProvider clock)
    {
        if (!await ValidAntiforgeryAsync(context, antiforgery)) return BadAntiforgery(context);
        if (!TryGetActor(context, out var adminId)) return Unauthenticated(context);
        if (!active && userId == adminId)
            return ApiProblemDetailsService.Problem(context, 409, "self_deactivation_forbidden", "Admins cannot deactivate their own account.");
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound(context);
        if (HasStaleVersion(context, user)) return AccountConflict(context);
        if (user.IsActive == active) return Results.Ok(new AccountStateResponse(user.Id, active));

        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            user.IsActive = active;
            if (active)
            {
                var profile = await db.Set<LeaderProfile>().SingleOrDefaultAsync(x => x.UserId == user.Id);
                if (profile is not null && profile.JoinedAt is null) { profile.JoinedAt = clock.GetUtcNow(); profile.Version = Guid.NewGuid(); }
            }
            var updated = await users.UpdateAsync(user);
            if (!updated.Succeeded) return UpdateFailed(context, updated, "Account could not be updated.");
            var sessionUpdate = await users.UpdateSecurityStampAsync(user);
            if (!sessionUpdate.Succeeded) return UpdateFailed(context, sessionUpdate, "Account session could not be updated.");
            db.AuditLogs.Add(AuditLog.AccountChanged(user.Id, adminId, Guid.NewGuid(), clock.GetUtcNow(),
                active ? AuditLog.AccountApproved : AuditLog.AccountDeactivated, (!active).ToString(), active.ToString()));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Ok(new AccountStateResponse(user.Id, active));
        });
    }

    private static async Task<IResult> SetRolesAsync(
        Guid userId, SetRolesRequest request, HttpContext context, IAntiforgery antiforgery,
        UserManager<CarpediemUser> users, RoleManager<IdentityRole<Guid>> roles,
        CarpediemDbContext db, TimeProvider clock)
    {
        if (!await ValidAntiforgeryAsync(context, antiforgery)) return BadAntiforgery(context);
        if (!TryGetActor(context, out var adminId)) return Unauthenticated(context);
        var desired = request?.Roles?.Distinct(StringComparer.Ordinal).ToArray();
        if (desired is null || desired.Length == 0 || desired.Any(role => !CarpediemRoles.All.Contains(role)))
            return ApiProblemDetailsService.Problem(context, 400, "invalid_roles", "Choose at least one recognized role.");
        if (userId == adminId && !desired.Contains(CarpediemRoles.Admin))
            return ApiProblemDetailsService.Problem(context, 409, "self_demotion_forbidden", "Admins cannot remove their own Admin role.");
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound(context);
        if (HasStaleVersion(context, user)) return AccountConflict(context);
        var current = await users.GetRolesAsync(user);
        foreach (var role in desired)
        {
            if (!await roles.RoleExistsAsync(role))
            {
                var result = await roles.CreateAsync(new IdentityRole<Guid>(role));
                if (!result.Succeeded && !await roles.RoleExistsAsync(role))
                    return ApiProblemDetailsService.Problem(context, 503, "account_update_failed", "Roles are temporarily unavailable.");
            }
        }
        var remove = current.Except(desired).ToArray();
        var add = desired.Except(current).ToArray();
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (remove.Length > 0)
            {
                var removed = await users.RemoveFromRolesAsync(user, remove);
                if (!removed.Succeeded) return UpdateFailed(context, removed, "Roles could not be updated.");
            }
            if (add.Length > 0)
            {
                var added = await users.AddToRolesAsync(user, add);
                if (!added.Succeeded) return UpdateFailed(context, added, "Roles could not be updated.");
            }
            if (remove.Length > 0 || add.Length > 0)
            {
                var sessionUpdate = await users.UpdateSecurityStampAsync(user);
                if (!sessionUpdate.Succeeded) return UpdateFailed(context, sessionUpdate, "Account session could not be updated.");
                db.AuditLogs.Add(AuditLog.AccountChanged(user.Id, adminId, Guid.NewGuid(), clock.GetUtcNow(),
                    AuditLog.AccountRolesChanged, string.Join(',', current.Order()), string.Join(',', desired.Order())));
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return Results.Ok(new AccountRolesResponse(user.Id, desired));
        });
    }

    // Existing clients may omit If-Match. The details editor supplies the version it displayed.
    private static bool HasStaleVersion(HttpContext context, CarpediemUser user) =>
        context.Request.Headers.TryGetValue("If-Match", out var version) &&
        version.ToString() != $"\"{user.ConcurrencyStamp}\"";

    private static IResult AccountConflict(HttpContext context) => ApiProblemDetailsService.Problem(context, 409,
        "account_conflict", "This account changed since you opened it. Load the latest account before trying again.");

    private static IResult UpdateFailed(HttpContext context, IdentityResult result, string title) =>
        result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure))
            ? AccountConflict(context)
            : ApiProblemDetailsService.Problem(context, 409, "account_update_failed", title);

    private static async Task<bool> ValidAntiforgeryAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (context.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false }) return false;
        try { await antiforgery.ValidateRequestAsync(context); return true; }
        catch (AntiforgeryValidationException) { return false; }
    }
    private static bool TryGetActor(HttpContext context, out Guid id) =>
        Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out id);
    private static IResult BadAntiforgery(HttpContext context) => ApiProblemDetailsService.Problem(context, 400, "antiforgery_failed", "The request could not be verified.");
    private static IResult Unauthenticated(HttpContext context) => ApiProblemDetailsService.Problem(context, 401, "unauthenticated", "The session is no longer active.");
    private static IResult NotFound(HttpContext context) => ApiProblemDetailsService.Problem(context, 404, "account_not_found", "Account not found.");
    private static IResult RegistrationAccepted() => Results.Accepted(value: new
    { message = "Registration received. An Admin must approve the account before sign-in." });

    private sealed record RegisterRequest(string UserName, string Email, string Password);
    public sealed record RegistrationForm(string UserName, string Email, string Password, string FullName,
        string Phone, string Location, string? School, bool SchoolNotApplicable, string? University,
        bool UniversityNotApplicable, string Skills, string Languages, IFormFile Photo);
    private sealed record SetRolesRequest(string[] Roles);
    private sealed record AccountStateResponse(Guid UserId, bool IsActive);
    private sealed record AccountRolesResponse(Guid UserId, string[] Roles);
}
