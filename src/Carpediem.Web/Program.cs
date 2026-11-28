using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Events;
using Carpediem.Modules.Identity;
using Carpediem.Modules.Identity.Infrastructure;
using Carpediem.Modules.Staffing;
using Carpediem.Web.Copilot;
using Carpediem.Web.Endpoints;
using Carpediem.Web.Errors;
using Carpediem.Web.Observability;
using Carpediem.Web.Security;
using Carpediem.Web.Workers;
using Serilog;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var keyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(keyPath))
{
    var keyDirectory = Path.GetFullPath(keyPath, builder.Environment.ContentRootPath);
    Directory.CreateDirectory(keyDirectory);
    builder.Services.AddDataProtection()
        .SetApplicationName("Carpediem")
        .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
}

builder.AddCarpediemObservability();
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public-registration", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
});
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuthorizationProblemResultHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["cookieAuth"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = "Carpediem.Session",
            Description = "Authenticated Carpediem session cookie.",
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, _) =>
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("cookieAuth", context.Document, null)] = [],
            });
        }
        if (operation.OperationId == "ProposeDraftWithCopilot")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        if (string.Equals(operation.OperationId, "AppointChiefLeader", StringComparison.Ordinal))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "Idempotency-Key",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Stable request token reused only when retrying the same appointment intent.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the original committed appointment.",
                    Required = true,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId is "AcceptMyChiefLeaderAppointment" or "DeclineMyChiefLeaderAppointment")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Opaque assignment version returned by the appointment read.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        if (operation.OperationId == "RecordExternalChiefLeaderAcceptance")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Opaque assignment version returned by the Admin appointment context.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed external acceptance.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "PublishDraftEvent")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Opaque Event version returned by the Draft Event read.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed Event publication.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "DeclareAvailability")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = false,
                Description = "Base64-encoded rowversion of the existing availability record when updating.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed availability declaration.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "SelectVolunteer")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed active team assignment.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "DirectAssignLeader")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed active team assignment.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "CancelAssignment")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = false,
                Description = "Base64-encoded rowversion of the existing assignment record for optimistic concurrency.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed assignment cancellation.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "AssignReplacementLeader")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed active replacement assignment.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "RescheduleEvent")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Base64-encoded rowversion of the event aggregate for optimistic concurrency.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        if (operation.OperationId == "CompleteEvent")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Base64-encoded rowversion of the event aggregate for optimistic concurrency.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            if (operation.Responses?.TryGetValue("200", out var replayResponse) == true &&
                replayResponse is OpenApiResponse concreteReplayResponse)
            {
                concreteReplayResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                concreteReplayResponse.Headers["Idempotent-Replay"] = new OpenApiHeader
                {
                    Description = "True when the response replays the committed completed event.",
                    Required = false,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                };
            }
        }
        if (operation.OperationId == "FinalizeAttendance")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        if (operation.OperationId == "CorrectAttendance")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = false,
                Description = "Base64-encoded rowversion of the existing attendance record for optimistic concurrency.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-XSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Antiforgery request token paired with the session cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        return Task.CompletedTask;
    });
    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (context.JsonTypeInfo.Type.Name is "DraftWriteInput" or "DraftUpdateRequest" or "DraftEventResponse")
        {
            schema.Required?.Remove("notes");
        }
        if (context.JsonTypeInfo.Type.Name == "CairoTimeInput")
        {
            schema.Required?.Remove("offset");
        }
        return Task.CompletedTask;
    });
});
builder.Services.AddCarpediemAntiforgery();
builder.Services.AddCarpediemPersistence(builder.Configuration);
builder.Services.AddCarpediemAuthorization();
builder.Services.AddEventsModule();
builder.Services.AddStaffingModule();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient("DraftOllama", (services, client) =>
{
    var configured = services.GetRequiredService<IConfiguration>()["DraftCopilot:Endpoint"] ?? "http://127.0.0.1:11434";
    if (!Uri.TryCreate(configured, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttp ||
        !System.Net.IPAddress.TryParse(endpoint.Host, out var address) || !System.Net.IPAddress.IsLoopback(address) ||
        endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
        throw new InvalidOperationException("Draft Copilot requires a loopback HTTP Ollama endpoint.");
    client.BaseAddress = endpoint;
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false });
builder.Services.AddSingleton<IDraftCandidateExtractor, OllamaDraftExtractor>();
builder.Services.Configure<EventLifecycleWorkerOptions>(builder.Configuration.GetSection(EventLifecycleWorkerOptions.SectionName));
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<EventLifecycleBackgroundWorker>();
}

var app = builder.Build();
var trustedProxyNetworks = app.Configuration.GetSection("ReverseProxy:TrustedNetworks")
    .GetChildren().Select(child => child.Value).Where(value => !string.IsNullOrWhiteSpace(value))
    .Select(value => System.Net.IPNetwork.Parse(value!)).ToArray();
if (app.Environment.IsProduction() && trustedProxyNetworks.Length == 0)
    throw new InvalidOperationException("Production requires ReverseProxy:TrustedNetworks for trusted client IP rate limiting.");
var trustedForwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 2,
};
trustedForwardedHeaders.KnownProxies.Clear();
trustedForwardedHeaders.KnownIPNetworks.Clear();
foreach (var network in trustedProxyNetworks) trustedForwardedHeaders.KnownIPNetworks.Add(network);

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers.TryGetValue("X-Correlation-ID", out var requested) &&
        Guid.TryParse(requested.ToString(), out var supplied)
        ? supplied
        : Guid.NewGuid();
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-ID"] = correlationId.ToString();
    await next();
});
app.UseSerilogRequestLogging(options =>
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms");
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/profile/me") ||
        context.Request.Path.StartsWithSegments("/api/leaders"))
    {
        context.Response.Headers.CacheControl = "no-store";
    }
    await next();
});
if (trustedProxyNetworks.Length > 0) app.UseForwardedHeaders(trustedForwardedHeaders);
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/healthz", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false,
});
app.MapHealthChecks("/api/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
});
app.MapSessionEndpoints();
app.MapDraftEventsEndpoints();
app.MapDraftCopilotEndpoints();
app.MapChiefLeaderAppointmentEndpoints();
app.MapChiefLeaderResponseEndpoints();
app.MapEventAvailabilityEndpoints();
app.MapEventTeamSelectionEndpoints();
app.MapEventDirectAssignmentEndpoints();
app.MapEventSelfCancellationEndpoints();
app.MapEventReplacementAssignmentEndpoints();
app.MapEventRescheduleEndpoints();
app.MapEventCompletionEndpoints();
app.MapAttendanceEndpoints();
app.MapLeaderHistoryEndpoints();
app.MapOperationalDashboardEndpoints();
app.MapEventCancellationEndpoints();
app.MapAccountEndpoints();
app.MapFeedbackEndpoints();
app.MapIncidentEndpoints();
app.MapNotificationEndpoints();

await app.Services.SeedDevelopmentIdentityAsync(app.Environment.IsDevelopment(), app.Configuration);
await app.RunAsync();

public partial class Program;
