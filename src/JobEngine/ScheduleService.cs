using Cronos;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class ScheduleService : IScheduleService
{
    private readonly IScheduleStore? _store;
    private readonly ILogger<ScheduleService> _logger;

    public ScheduleService(ILogger<ScheduleService> logger)
    {
        _logger = logger;
        _store = null;
    }

    public ScheduleService(ILogger<ScheduleService> logger, IScheduleStore store)
    {
        _logger = logger;
        _store = store;
    }

    public DateTime? GetNextFireTime(string cronExpression, DateTime from, string? timezone = null)
    {
        try
        {
            var cron = CronExpression.Parse(cronExpression);
            var tz = string.IsNullOrEmpty(timezone) ? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(timezone);
            return cron.GetNextOccurrence(from, tz);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invalid cron expression: {Cron}", cronExpression);
            return null;
        }
    }

    public async Task<string> RegisterScheduleAsync(ScheduleDefinition schedule, CancellationToken cancellationToken = default)
    {
        if (_store == null)
            throw new InvalidOperationException("Schedule store not configured. Add AddSqliteScheduleStore() when using event-driven mode.");
        var nextFire = GetNextFireTime(schedule.CronExpression, DateTime.UtcNow, schedule.Timezone) ?? DateTime.UtcNow;
        return await _store.UpsertAsync(schedule, nextFire, cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleFire>> GetDueSchedulesAsync(int limit, CancellationToken cancellationToken = default)
    {
        if (_store == null) return Array.Empty<ScheduleFire>();
        return await _store.GetDueAsync(limit, cancellationToken);
    }

    public async Task UpdateNextFireAsync(string scheduleId, DateTime nextFire, CancellationToken cancellationToken = default)
    {
        if (_store != null)
            await _store.UpdateNextFireAsync(scheduleId, nextFire, cancellationToken);
    }
}
