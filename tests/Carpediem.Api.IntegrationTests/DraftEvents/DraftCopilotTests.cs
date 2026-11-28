using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Carpediem.Api.IntegrationTests.Infrastructure;
using Carpediem.Modules.Events.Application.Drafts;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Web.Copilot;
using Carpediem.Web.Endpoints;
using Carpediem.Web.Observability;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Carpediem.Api.IntegrationTests.DraftEvents;

[Collection(nameof(SqlServerFixtureGroup))]
public sealed class DraftCopilotTests(SqlServerFixture sqlServer, ITestOutputHelper output)
{
    private const string Route = "/api/events/draft-copilot/proposal";
    private const string Description = "Draft Blue Lantern at Cedar Hall tomorrow from 14:00 to 16:00.";

    [Fact]
    public async Task ProposalCannotWriteAndExplicitSubmitReplaysTheSameDraft()
    {
        var traces = new System.Collections.Concurrent.ConcurrentQueue<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == DraftCopilotTelemetry.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = span => traces.Enqueue($"{span.DisplayName} {span.TraceId} " +
                $"{span.GetTagItem("carpediem.correlation_id")} {span.GetTagItem("carpediem.execution.outcome")}")
        };
        ActivitySource.AddActivityListener(listener);
        var extractor = new Extractor();
        await using var harness = await StartAsync(extractor);
        using var proposed = await SendAsync(harness);
        Assert.Equal(HttpStatusCode.OK, proposed.StatusCode);
        var accepted = (await proposed.Content.ReadFromJsonAsync<DraftProposalResponse>())!;
        Assert.Equal("ready", accepted.Proposal.Status);
        Assert.Equal("Blue Lantern", accepted.Proposal.Title);
        using var before = await harness.Client.GetAsync("/api/events/drafts");
        Assert.Contains("\"items\":[]", await before.Content.ReadAsStringAsync());

        var key = Guid.NewGuid();
        using var first = await SubmitAsync();
        using var replay = await SubmitAsync();
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal("true", Assert.Single(replay.Headers.GetValues("Idempotent-Replay")));

        Assert.Contains(traces, trace => trace.StartsWith("draft.inference ", StringComparison.Ordinal));
        Assert.Contains(traces, trace => trace.StartsWith("draft.validation ", StringComparison.Ordinal));
        Assert.Contains(traces, trace => trace.StartsWith("draft.approval ", StringComparison.Ordinal));
        Assert.Contains(traces, trace => trace.Contains($"{accepted.CorrelationId} created", StringComparison.Ordinal));
        Assert.Contains(traces, trace => trace.Contains($"{accepted.CorrelationId} replayed", StringComparison.Ordinal));
        foreach (var trace in traces) output.WriteLine(trace);

        async Task<HttpResponseMessage> SubmitAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/events/drafts")
            {
                Content = JsonContent.Create(new DraftWriteInput(accepted.Proposal.Title, accepted.Proposal.Start,
                    accepted.Proposal.End, accepted.Proposal.Location, null))
            };
            request.Headers.Add("Idempotency-Key", key.ToString());
            request.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
            request.Headers.Add("X-Draft-Proposal", accepted.CorrelationId.ToString());
            request.Headers.Add("X-Correlation-ID", accepted.CorrelationId.ToString());
            return await harness.Client.SendAsync(request);
        }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public async Task ProductionRequiresBothFlagsBeforeExtraction(bool generalEnabled, bool productionEnabled, bool expected)
    {
        var extractor = new Extractor();
        await using var harness = await DraftApiTestHarness.StartAsync(sqlServer,
            configureServices: services => services.AddSingleton<IDraftCandidateExtractor>(extractor),
            additionalConfiguration: new Dictionary<string, string?>
            {
                ["DraftCopilot:Enabled"] = generalEnabled.ToString(),
                ["DraftCopilot:ProductionEnabled"] = productionEnabled.ToString(),
                ["ReverseProxy:TrustedNetworks:0"] = "127.0.0.0/8",
                ["EventLifecycleWorker:Enabled"] = "false"
            },
            environmentName: "Production");

        using var availability = await harness.Client.GetAsync("/api/events/draft-copilot/availability");
        Assert.Equal(HttpStatusCode.OK, availability.StatusCode);
        Assert.Contains("no-store", availability.Headers.CacheControl!.ToString());
        using var json = System.Text.Json.JsonDocument.Parse(await availability.Content.ReadAsStringAsync());
        Assert.Equal(expected, json.RootElement.GetProperty("enabled").GetBoolean());

        using var response = await SendAsync(harness);
        Assert.Equal(expected ? HttpStatusCode.OK : HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(expected ? 1 : 0, extractor.Calls);
    }

    [Fact]
    public async Task AuthorizationAndAntiforgeryAreCheckedBeforeExtraction()
    {
        var extractor = new Extractor();
        await using var harness = await StartAsync(extractor);
        using var missingToken = await SendAsync(harness, false);
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        harness.Factory.ActorRole = CarpediemRoles.Leader;
        using var forbidden = await SendAsync(harness);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        harness.Factory.ActorUserId = null;
        using var anonymous = await SendAsync(harness);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(0, extractor.Calls);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.BadGateway)]
    [InlineData(false, HttpStatusCode.ServiceUnavailable)]
    public async Task ProviderFailuresReturnTypedResponses(bool invalid, HttpStatusCode expected)
    {
        var extractor = new Extractor
        {
            Failure = invalid ? new InvalidDraftModelOutputException() : new HttpRequestException("Synthetic outage")
        };
        await using var harness = await StartAsync(extractor);
        using var response = await SendAsync(harness);
        Assert.Equal(expected, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(invalid ? "invalid_model_output" : "provider_unavailable", body);
        Assert.DoesNotContain("Synthetic outage", body);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"intent\":\"create\",\"title\":8,\"location\":null,\"date\":null,\"endDate\":null,\"startTime\":null,\"endTime\":null,\"notes\":null}")]
    [InlineData("{\"intent\":\"publish\",\"title\":null,\"location\":null,\"date\":null,\"endDate\":null,\"startTime\":null,\"endTime\":null,\"notes\":null}")]
    public void InvalidModelContractIsNeverInterpreted(string body) =>
        Assert.Throws<InvalidDraftModelOutputException>(() => OllamaDraftExtractor.ReadCandidates(body));

    private Task<DraftApiTestHarness> StartAsync(Extractor extractor) => DraftApiTestHarness.StartAsync(sqlServer,
        configureServices: services => services.AddSingleton<IDraftCandidateExtractor>(extractor),
        additionalConfiguration: new Dictionary<string, string?> { ["DraftCopilot:Enabled"] = "true" });

    private static Task<HttpResponseMessage> SendAsync(DraftApiTestHarness harness, bool token = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Route) { Content = JsonContent.Create(new { description = Description }) };
        if (token) request.Headers.Add("X-XSRF-TOKEN", harness.AntiforgeryToken);
        return SendAndDisposeAsync(harness.Client, request);
    }

    private static async Task<HttpResponseMessage> SendAndDisposeAsync(HttpClient client, HttpRequestMessage request)
    {
        using (request) return await client.SendAsync(request);
    }

    private sealed class Extractor : IDraftCandidateExtractor
    {
        public int Calls { get; private set; }
        public Exception? Failure { get; init; }

        public Task<DraftExtraction> ExtractAsync(string description, CancellationToken cancellationToken)
        {
            Calls++;
            return Failure is not null ? Task.FromException<DraftExtraction>(Failure) : Task.FromResult(new DraftExtraction(
                new DraftCandidates("create", "Blue Lantern", "Cedar Hall", "tomorrow", null, "14:00", "16:00", null), 50, 20));
        }
    }
}
