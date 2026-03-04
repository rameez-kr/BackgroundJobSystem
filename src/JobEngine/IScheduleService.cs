namespace JobEngine;

/// <summary>
/// Schedule service for cron, calendar, and event rules.
/// </summary>
public interface IScheduleService
{
    /// <summary>
    /// Parse cron and compute next fire time.
    /// </summary>
    DateTime? GetNextFireTime(string cronExpression, DateTime from, string? timezone = null);

    /// <summary>
    /// Register a schedule. Returns schedule ID.
    /// </summary>
    Task<string> RegisterScheduleAsync(ScheduleDefinition schedule, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get schedules due for firing (for dispatcher).
    /// </summary>
    Task<IReadOnlyList<ScheduleFire>> GetDueSchedulesAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update next fire time after firing.
    /// </summary>
    Task UpdateNextFireAsync(string scheduleId, DateTime nextFire, CancellationToken cancellationToken = default);
}

public record ScheduleDefinition(
    string? ScheduleId,
    string? TenantId,
    string CronExpression,
    string? Timezone,
    string JobType,
    string? Payload,
    MisfirePolicy MisfirePolicy = MisfirePolicy.FireOnce
);

public record ScheduleFire(string ScheduleId, string CronExpression, string? Timezone, string JobType, string? Payload, string? TenantId, DateTime FireTime);

public enum MisfirePolicy
{
    Skip,
    FireOnce,
    CatchUp
}
