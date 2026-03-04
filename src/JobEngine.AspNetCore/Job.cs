namespace JobEngine.AspNetCore;

/// <summary>
/// Fluent API for background jobs. Hangfire-style developer experience.
/// </summary>
/// <example>
/// <code>
/// // Immediate execution
/// await Job.EnqueueAsync("WelcomeEmailJob", new { email = "user@example.com" });
///
/// // Delayed execution (5 minutes from now)
/// await Job.ScheduleAsync("CleanupJob", TimeSpan.FromMinutes(5));
///
/// // At specific time
/// await Job.ScheduleAsync("ReportJob", DateTime.Today.AddHours(9));
///
/// // Recurring (daily at midnight)
/// await Job.RecurringAsync("cleanup", "CleanLogsJob", Cron.Daily);
///
/// // Chain: A → B → C
/// await Job.Chain()
///     .Then("JobA")
///     .Then("JobB")
///     .Then("JobC")
///     .EnqueueAsync();
/// </code>
/// </example>
public static class Job
{
    /// <summary>
    /// Enqueue a job for immediate execution.
    /// </summary>
    public static Task<string> EnqueueAsync(string jobType, object? payload = null, CancellationToken cancellationToken = default) =>
        JobClient.EnqueueAsync(jobType, payload, cancellationToken: cancellationToken);

    /// <summary>
    /// Fire-and-forget: enqueue without awaiting.
    /// </summary>
    public static void Enqueue(string jobType, object? payload = null) =>
        JobClient.Enqueue(jobType, payload);

    /// <summary>
    /// Schedule a job to run after a delay.
    /// </summary>
    public static Task<string> ScheduleAsync(string jobType, TimeSpan delay, object? payload = null, CancellationToken cancellationToken = default) =>
        ScheduleAsync(jobType, DateTime.UtcNow.Add(delay), payload, cancellationToken);

    /// <summary>
    /// Schedule a job to run at a specific time.
    /// </summary>
    public static Task<string> ScheduleAsync(string jobType, DateTime at, object? payload = null, CancellationToken cancellationToken = default) =>
        JobClient.ScheduleAsync(jobType, at, payload, cancellationToken: cancellationToken);

    /// <summary>
    /// Register a recurring job. Uses scheduleId for idempotency (same ID = update).
    /// </summary>
    /// <param name="scheduleId">Unique ID for this schedule (e.g. "daily-cleanup")</param>
    /// <param name="jobType">Job type to run</param>
    /// <param name="cronExpression">Cron expression (e.g. Cron.Daily, "0 */5 * * * *")</param>
    /// <param name="payload">Optional payload</param>
    public static Task<string> RecurringAsync(string scheduleId, string jobType, string cronExpression, object? payload = null, string? timezone = null, CancellationToken cancellationToken = default) =>
        JobClient.RecurringAsync(scheduleId, jobType, cronExpression, payload, timezone, cancellationToken);

    /// <summary>
    /// Create a job chain (DAG). Call EnqueueAsync() to start execution.
    /// </summary>
    public static JobChainBuilder Chain() => new();
}
