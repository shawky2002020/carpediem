using System.Security.Claims;
using System.Text.Encodings.Web;
using Carpediem.Modules.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Carpediem.Api.IntegrationTests.Infrastructure;

public sealed class CarpediemWebApplicationFactory(string connectionString) : WebApplicationFactory<Program>
{
    public IReadOnlyDictionary<string, string?>? AdditionalConfiguration { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorRole { get; set; }
    public Action<IServiceCollection>? ConfigureServicesForTest { get; set; }

    public HttpClient CreateHttpsClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Carpediem"] = connectionString,
                ["ProfilePhotos:EnforceAfterUtc"] = "2099-01-01T00:00:00Z",
                ["ProfilePhotos:AllowLegacyRegistration"] = "true",
            };
            if (AdditionalConfiguration is not null)
                foreach (var pair in AdditionalConfiguration) settings[pair.Key] = pair.Value;
            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureServices(services =>
        {
            services.AddSingleton(this);
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, _ => { });
            ConfigureServicesForTest?.Invoke(services);
        });
    }
}

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    CarpediemWebApplicationFactory factory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "IntegrationTest";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (factory.ActorUserId is not { } userId)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        if (factory.ActorRole is { } role)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
