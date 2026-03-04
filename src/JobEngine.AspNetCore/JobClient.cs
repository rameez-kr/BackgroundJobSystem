using System.Text.Json;
using JobEngine;
using JobEngine.Models;
using Microsoft.Extensions.DependencyInjection;

namespace JobEngine.AspNetCore;

/// <summary>
/// Static API for enqueueing jobs. Use when IJobClient is not available via DI.
/// </summary>
public static class JobClient
{
    /// <summary>
    /// Enqueue a job for immediate execution.
    /// </summary>
    /// <param name="jobType">Registered job type name</param>
    /// <param name="payload">Object to serialize as JSON (or null for "{}")</param>
    /// <param name="maxRetries">Max retry attempts (default: 3)</param>
    /// <returns>Job ID</returns>
    public static async Task<string> EnqueueAsync(string jobType, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        var client = GetClient();
        return await client.EnqueueAsync(jobType, payload, maxRetries, tenantId, idempotencyKey, cancellationToken);
    }

    /// <summary>
    /// Enqueue a job for execution at a specific time.
    /// </summary>
    public static async Task<string> ScheduleAsync(string jobType, DateTime scheduledAt, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        var client = GetClient();
        return await client.ScheduleAsync(jobType, scheduledAt, payload, maxRetries, tenantId, idempotencyKey, cancellationToken);
    }

    /// <summary>
    /// Fire-and-forget: enqueue without awaiting. Use when you don't need the job ID.
    /// </summary>
    public static void Enqueue(string jobType, object? payload = null, int maxRetries = 3)
    {
        _ = EnqueueAsync(jobType, payload, maxRetries);
    }

    /// <summary>
    /// Register a recurring job.
    /// </summary>
    public static async Task<string> RecurringAsync(string scheduleId, string jobType, string cronExpression, object? payload = null, string? timezone = null, CancellationToken cancellationToken = default)
    {
        var client = GetClient();
        return await client.RecurringAsync(scheduleId, jobType, cronExpression, payload, timezone, null, cancellationToken);
    }

    private static IJobClient GetClient()
    {
        var provider = BackgroundJobServiceProvider.ServiceProvider;
        return provider?.GetService<IJobClient>() ?? throw new InvalidOperationException(
            "JobEngine not configured. Call AddBackgroundJobSystem() in Program.cs");
    }
}

internal static class BackgroundJobServiceProvider
{
    internal static IServiceProvider? ServiceProvider { get; set; }
}
