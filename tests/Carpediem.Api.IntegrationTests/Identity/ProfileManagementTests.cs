using System.Net;
using System.Net.Http.Json;
using Carpediem.Api.IntegrationTests.Infrastructure;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace Carpediem.Api.IntegrationTests.Identity;

[Collection(nameof(SqlServerFixtureGroup))]
public sealed class ProfileManagementTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task SignupRejectsMissingOrInvalidPhotoBeforeCreatingIdentityAndPreservesFirstValidSubmission()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer, additionalConfiguration: Enforced());
        harness.Factory.ActorUserId = null;
        var token = (await harness.Client.GetFromJsonAsync<Token>("/api/session/antiforgery"))!.RequestToken;
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(harness, token, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(harness, token, [1, 2, 3])).StatusCode);
        await using (var scope = harness.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
            Assert.False(await db.Users.AnyAsync(x => x.UserName == "complete.signup"));
        }
        var image = await ImageAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(harness, token, image, fullName: "")).StatusCode);
        var first = await RegisterAsync(harness, token, image);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        var duplicate = await RegisterAsync(harness, token, image, fullName: "Retry must not overwrite");
        Assert.Equal(HttpStatusCode.Accepted, duplicate.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await duplicate.Content.ReadAsStringAsync());
        await using (var scope = harness.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
            var user = await db.Users.SingleAsync(x => x.UserName == "complete.signup");
            Assert.False(user.IsActive);
            Assert.Equal("Synthetic Leader", (await db.Set<LeaderProfile>().SingleAsync(x => x.UserId == user.Id)).FullName);
            Assert.Single(await db.Set<ProfilePhoto>().Where(x => x.UserId == user.Id).ToListAsync());
            Assert.Single(await db.AuditLogs.Where(x => x.ResourceId == user.Id && x.Action == "AccountRegistrationRequested").ToListAsync());
        }
    }

    [Fact]
    public async Task MissingPhotoLimitsLeaderUntilVersionedAuthenticatedPhotoSetupCompletes()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer, "Leader", additionalConfiguration: Enforced());
        var session = await harness.Client.GetFromJsonAsync<Session>("/api/session/me");
        Assert.True(session!.RequiresPhotoSetup);
        var blocked = await harness.Client.GetAsync("/api/profile/me");
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Equal("profile_photo_required", (await blocked.Content.ReadFromJsonAsync<Problem>())!.Code);
        Assert.Equal(HttpStatusCode.OK, (await harness.Client.GetAsync("/api/profile/me/details")).StatusCode);

        using var photoBody = new MultipartFormDataContent();
        photoBody.Add(new ByteArrayContent(await ImageAsync()), "photo", "fixture.png");
        using var upload = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/photo") { Content = photoBody };
        upload.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
        upload.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        Assert.Equal(HttpStatusCode.OK, (await harness.Client.SendAsync(upload)).StatusCode);
        Assert.False((await harness.Client.GetFromJsonAsync<Session>("/api/session/me"))!.RequiresPhotoSetup);
        var photo = await harness.Client.GetAsync("/api/profile/me/photo");
        Assert.Equal("image/jpeg", photo.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-store", photo.Headers.CacheControl!.ToString(), StringComparison.Ordinal);

        using var staleBody = new MultipartFormDataContent();
        staleBody.Add(new ByteArrayContent(await ImageAsync()), "photo", "fixture.png");
        using var stale = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/photo") { Content = staleBody };
        stale.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
        stale.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        Assert.Equal(HttpStatusCode.Conflict, (await harness.Client.SendAsync(stale)).StatusCode);
        harness.Factory.ActorUserId = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.Client.GetAsync("/api/profile/me/photo")).StatusCode);
    }

    [Fact]
    public async Task SelfProfileEditingRequiresAntiforgeryAndCurrentVersionAndCannotChangeIdentityEmail()
    {
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer, "Leader");
        var input = new { fullName = "Synthetic Leader", phone = "+20 1000000000", location = "Cairo", school = (string?)null,
            schoolNotApplicable = true, university = "Synthetic university", universityNotApplicable = false, skills = "First aid", languages = "Arabic", email = "changed@example.invalid" };
        using var denied = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/details") { Content = JsonContent.Create(input) };
        denied.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        using var deniedResponse = await harness.Client.SendAsync(denied);
        Assert.True(deniedResponse.StatusCode == HttpStatusCode.BadRequest, await deniedResponse.Content.ReadAsStringAsync());
        Assert.Equal("antiforgery_failed", (await deniedResponse.Content.ReadFromJsonAsync<Problem>())!.Code);
        using var save = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/details") { Content = JsonContent.Create(input) };
        save.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
        save.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        Assert.Equal(HttpStatusCode.OK, (await harness.Client.SendAsync(save)).StatusCode);
        using var stale = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/details") { Content = JsonContent.Create(input) };
        stale.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
        stale.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        Assert.Equal(HttpStatusCode.Conflict, (await harness.Client.SendAsync(stale)).StatusCode);
        await using var scope = harness.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CarpediemDbContext>();
        Assert.Equal("actor@localhost.invalid", (await db.Users.SingleAsync(x => x.Id == harness.ActorUserId)).Email);
    }

    private static Dictionary<string, string?> Enforced() => new() { ["ProfilePhotos:EnforceAfterUtc"] = "2000-01-01T00:00:00Z", ["ProfilePhotos:AllowLegacyRegistration"] = "false" };
    private static async Task<byte[]> ImageAsync() { await Task.CompletedTask; using var image = new SKBitmap(32, 32); using var encoded = image.Encode(SKEncodedImageFormat.Png, 100); return encoded.ToArray(); }
    private static async Task<HttpResponseMessage> RegisterAsync(DraftApiTestHarness harness, string token, byte[]? photo, string fullName = "Synthetic Leader")
    {
        using var form = new MultipartFormDataContent();
        foreach (var pair in new Dictionary<string, string> { ["userName"] = "complete.signup", ["email"] = "signup@example.invalid", ["password"] = "Synthetic123!",
            ["fullName"] = fullName, ["phone"] = "+20 1000000000", ["location"] = "Cairo", ["schoolNotApplicable"] = "true", ["universityNotApplicable"] = "true", ["skills"] = "Organizing", ["languages"] = "Arabic" })
            form.Add(new StringContent(pair.Value), pair.Key);
        if (photo is not null) form.Add(new ByteArrayContent(photo), "photo", "synthetic.png");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/register") { Content = form };
        request.Headers.Add("X-XSRF-TOKEN", token);
        return await harness.Client.SendAsync(request);
    }
    private sealed record Token(string RequestToken);
    private sealed record Session(bool RequiresPhotoSetup);
    private sealed record Problem(string Code);
}
