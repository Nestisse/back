using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shared.Observability.Match;

namespace backend.Extensions;

public static class OpenTelemetryExtension
{
    private const string DefaultServiceName = "sae-backend";

    public static WebApplicationBuilder AddAppOpenTelemetry(this WebApplicationBuilder builder)
    {
        var endpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
            ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            builder.Services.AddSingleton<IMatchTelemetry, NullMatchTelemetry>();
            return builder;
        }

        var serviceName = builder.Configuration["OTEL_SERVICE_NAME"]
            ?? Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME")
            ?? DefaultServiceName;

        builder.Services.AddSingleton<IMatchTelemetry, MatchTelemetry>();

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddSource(MatchTelemetry.ActivitySourceName))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter(MatchTelemetry.MeterName))
            .UseOtlpExporter();

        return builder;
    }
}
