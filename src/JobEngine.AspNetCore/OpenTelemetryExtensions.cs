using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace JobEngine.AspNetCore;

/// <summary>
/// OpenTelemetry instrumentation for the background job system.
/// Traces, metrics, and logs for job execution.
/// </summary>
public static class OpenTelemetryExtensions
{
    /// <summary>
    /// Add OpenTelemetry for the job system. Chain .WithTracing(t => t.AddConsoleExporter()) for dev.
    /// </summary>
    public static IServiceCollection AddBackgroundJobTelemetry(this IServiceCollection services, string? serviceName = null)
    {
        serviceName ??= "BackgroundJobSystem";

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(builder =>
            {
                builder.AddSource(JobEngineActivitySource.Name);
                builder.AddAspNetCoreInstrumentation();
            })
            .WithMetrics(builder =>
            {
                builder.AddMeter(JobEngineMetrics.MeterName);
                builder.AddAspNetCoreInstrumentation();
            });

        return services;
    }
}

public static class JobEngineActivitySource
{
    public static readonly string Name = "JobEngine";
    public static readonly System.Diagnostics.ActivitySource Source = new(Name, "1.0.0");
}

public static class JobEngineMetrics
{
    public static readonly string MeterName = "JobEngine";
}
