namespace JobEngine.AspNetCore;

/// <summary>
/// Simple API for enqueueing background jobs. Inject this or use <see cref="JobClient"/>.
/// </summary>
public interface IJobClient
{
    /// <summary>
    /// Enqueue a job for immediate execution.
    /// </summary>
    /// <param name="jobType">Registered job type name (e.g. "SendEmailJob")</param>
    /// <param name="payload">JSON payload for the job</param>
    /// <param name="maxRetries">Max retry attempts on failure (default: 3)</param>
    /// <param name="tenantId">Tenant ID for multi-tenant isolation (event-driven mode)</param>
    /// <param name="idempotencyKey">Idempotency key for exactly-once (event-driven mode)</param>
    /// <returns>Job ID</returns>
    Task<string> EnqueueAsync(string jobType, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enqueue a job for execution at a specific time.
    /// </summary>
    Task<string> ScheduleAsync(string jobType, DateTime scheduledAt, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Register a recurring job. Same scheduleId updates existing.
    /// </summary>
    Task<string> RecurringAsync(string scheduleId, string jobType, string cronExpression, object? payload = null, string? timezone = null, string? tenantId = null, CancellationToken cancellationToken = default);
}
