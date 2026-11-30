using System.Net;
using FastEndpoints;
using Microsoft.AspNetCore.HttpOverrides;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using Polly;
using TrainBooking.Api.Background;
using TrainBooking.Api.Http;
using TrainBooking.Api.Logging;
using TrainBooking.Application;
using TrainBooking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddAppLogging();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddFastEndpoints();

// Releases the seats of unpaid bookings whose seat hold has run out.
builder.Services.AddHostedService<BookingExpiryService>();

// Copies searchable data from MySQL to Elasticsearch when the API starts.
builder.Services.AddHostedService<SearchIndexInitializer>();

// Unhandled exceptions become a 500 problem response instead of an empty body.
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();
builder.Services.AddProblemDetails();

// OpenTelemetry metrics exposed in Prometheus format at /metrics
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("TrainBooking.Api"))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

builder.Services.AddResiliencePipeline("BookingPipeline", pipelineBuilder =>
{
    pipelineBuilder.AddRetry(new Polly.Retry.RetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromSeconds(2),
        BackoffType = DelayBackoffType.Exponential
    });

    pipelineBuilder.AddCircuitBreaker(new Polly.CircuitBreaker.CircuitBreakerStrategyOptions
    {
        FailureRatio = 0.5,
        SamplingDuration = TimeSpan.FromSeconds(10),
        BreakDuration = TimeSpan.FromSeconds(30)
    });

    pipelineBuilder.AddTimeout(TimeSpan.FromSeconds(5));
});

// The API runs behind nginx: take the client address and scheme from X-Forwarded-For/-Proto.
// Only proxies on loopback are trusted by default; more can be added in ForwardedHeaders:KnownProxies.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        options.KnownProxies.Add(IPAddress.Parse(proxy));
});

var app = builder.Build();

// First, so everything after it (logs included) sees the real client address.
app.UseForwardedHeaders();

// Before request logging, so the request's log line carries the CorrelationId.
app.UseMiddleware<RequestIdMiddleware>();

// Outside the exception handler, so a failed request is logged with its final status code.
app.UseAppRequestLogging();

app.UseExceptionHandler();

app.UseFastEndpoints();

app.MapPrometheusScrapingEndpoint();

app.MapGet("/", () => "Hi");

app.Run();

// Exposes the entry point to WebApplicationFactory in the integration tests.
public partial class Program;
