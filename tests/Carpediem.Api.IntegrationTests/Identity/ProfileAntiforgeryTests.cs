using System.Net;
using System.Net.Http.Json;
using Carpediem.Api.IntegrationTests.Infrastructure;

namespace Carpediem.Api.IntegrationTests.Identity;

public sealed class ProfileAntiforgeryTests
{
    [Fact]
    public async Task ProfileWriteRejectsMissingAntiforgeryBeforeDatabaseAccess()
    {
        await using var factory = new CarpediemWebApplicationFactory(
            "Server=localhost;Database=Unused;User Id=sa;Password=Unused;TrustServerCertificate=True")
            { ActorUserId = Guid.NewGuid(), ActorRole = "Leader" };
        using var client = factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/profile/me/details")
        {
            Content = JsonContent.Create(new { fullName = "Synthetic Leader", phone = "+20 1000000000", location = "Cairo",
                school = (string?)null, schoolNotApplicable = true, university = "Synthetic university",
                universityNotApplicable = false, skills = "First aid", languages = "Arabic", email = "changed@example.invalid" }),
        };
        request.Headers.IfMatch.ParseAdd($"\"{Guid.Empty}\"");
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, await response.Content.ReadAsStringAsync());
        Assert.Equal("antiforgery_failed", (await response.Content.ReadFromJsonAsync<Problem>())!.Code);
    }

    private sealed record Problem(string Code);
}
