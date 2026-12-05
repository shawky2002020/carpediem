using System.Diagnostics;
using Carpediem.Modules.Events.Application.Drafts;
using Carpediem.Modules.Identity.Authorization;
using Carpediem.Web.Copilot;
using Carpediem.Web.Errors;
using Carpediem.Web.Observability;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace Carpediem.Web.Endpoints;

public static class DraftCopilotEndpoints
{
    public static IEndpointRouteBuilder MapDraftCopilotEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/events/draft-copilot")
            .WithTags("Draft Copilot").RequireAuthorization(AuthorizationPolicies.RequireAdmin);
        group.MapGet("/availability", (HttpContext context, IConfiguration configuration, IHostEnvironment environment) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { enabled = IsEnabled(configuration, environment) });
        }).WithName("DraftCopilotAvailability");
        group.MapPost("/proposal", ProposeAsync).WithName("ProposeDraftWithCopilot")
            .WithMetadata(new RequireAntiforgeryTokenAttribute(), new RequestSizeLimitAttribute(16384))
            .Produces<DraftProposalResponse>()
            .Produces<ApiProblemResponse>(400, "application/problem+json")
            .Produces<ApiProblemResponse>(401, "application/problem+json")
            .Produces<ApiProblemResponse>(403, "application/problem+json")
            .Produces<ApiProblemResponse>(404, "application/problem+json")
            .Produces<ApiProblemResponse>(429, "application/problem+json")
            .Produces<ApiProblemResponse>(502, "application/problem+json")
            .Produces<ApiProblemResponse>(503, "application/problem+json");
        return endpoints;
    }

    private static bool IsEnabled(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue<bool>("DraftCopilot:Enabled") &&
        (!environment.IsProduction() || configuration.GetValue<bool>("DraftCopilot:ProductionEnabled"));

    private static async Task<IResult> ProposeAsync(DraftProposalRequest input, HttpContext context, IConfiguration configuration,
        IHostEnvironment environment, IAntiforgery antiforgery, IDraftCandidateExtractor extractor, TimeProvider clock, ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IsEnabled(configuration, environment))
            return ApiProblemDetailsService.Problem(context, 404, "copilot_disabled", "Draft assistance is unavailable.");
        if (context.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false })
            return ApiProblemDetailsService.Problem(context, 400, "antiforgery_failed", "The request could not be verified.");
        try { await antiforgery.ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException)
        {
            return ApiProblemDetailsService.Problem(context, 400, "antiforgery_failed", "The request could not be verified.");
        }
        if (string.IsNullOrWhiteSpace(input.Description) || input.Description.Length > 1500 ||
            input.Description.Any(c => char.IsControl(c) && c is not ('\t' or '\r' or '\n')))
            return ApiProblemDetailsService.Problem(context, 400, "invalid_description", "Enter an event description up to 1,500 characters.");

        var correlationId = (Guid)context.Items["CorrelationId"]!;
        var logger = loggerFactory.CreateLogger(DraftCopilotTelemetry.SourceName);
        var model = configuration["DraftCopilot:Model"] ?? OllamaDraftExtractor.DefaultModel;
        using var span = DraftCopilotTelemetry.Source.StartActivity("draft.proposal");
        span?.SetTag("carpediem.correlation_id", correlationId);
        span?.SetTag("gen_ai.request.model", model);
        span?.SetTag("carpediem.prompt.version", OllamaDraftExtractor.PromptVersion);
        var timer = Stopwatch.StartNew();
        var trustedNow = clock.GetUtcNow();
        DraftExtraction extraction;
        try
        {
            using var inference = DraftCopilotTelemetry.Source.StartActivity("draft.inference");
            inference?.SetTag("gen_ai.request.model", model);
            try
            {
                extraction = await extractor.ExtractAsync(input.Description, cancellationToken);
                inference?.SetTag("gen_ai.usage.input_tokens", extraction.InputTokens);
                inference?.SetTag("gen_ai.usage.output_tokens", extraction.OutputTokens);
                Record("inference", "completed", 0, extraction);
            }
            catch
            {
                inference?.SetStatus(ActivityStatusCode.Error);
                throw;
            }
        }
        catch (InvalidDraftModelOutputException)
        {
            Record("inference", "invalid_output", 0);
            return ApiProblemDetailsService.Problem(context, 502, "invalid_model_output", "The suggestion could not be verified. Retry or enter the details manually.");
        }
        catch (DraftProviderBusyException)
        {
            context.Response.Headers.RetryAfter = "5";
            Record("inference", "busy", 0);
            return ApiProblemDetailsService.Problem(context, 429, "provider_busy", "Draft assistance is busy. Retry in a moment.");
        }
        catch (Exception error) when (error is HttpRequestException or IOException ||
            (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            Record("inference", "unavailable", 0);
            return ApiProblemDetailsService.Problem(context, 503, "provider_unavailable", "Draft assistance is unavailable. Retry or complete the form manually.");
        }

        using var validation = DraftCopilotTelemetry.Source.StartActivity("draft.validation");
        var proposal = DraftProposalInterpreter.Interpret(input.Description, extraction.Candidates, trustedNow);
        validation?.SetTag("carpediem.proposal.status", proposal.Status);
        validation?.SetTag("carpediem.clarification.count", proposal.Clarifications.Count);
        Record("validation", proposal.Status, proposal.Clarifications.Count, extraction);
        return Results.Ok(new DraftProposalResponse(correlationId, proposal, new DraftProposalMetrics(model,
            OllamaDraftExtractor.PromptVersion, timer.ElapsedMilliseconds, extraction.InputTokens, extraction.OutputTokens)));

        void Record(string stage, string result, int issues, DraftExtraction? response = null) =>
            DraftCopilotTelemetry.Proposal(logger, stage, result, correlationId, model, OllamaDraftExtractor.PromptVersion,
                timer.ElapsedMilliseconds, issues, response?.InputTokens, response?.OutputTokens);
    }
}

public sealed record DraftProposalRequest(string? Description);
public sealed record DraftProposalMetrics(string Model, string PromptVersion, long ElapsedMs, int? InputTokens, int? OutputTokens);
public sealed record DraftProposalResponse(Guid CorrelationId, DraftProposal Proposal, DraftProposalMetrics Metrics);
