namespace JobEngine;

public interface IScheduleStore
{
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);
    Task<string> UpsertAsync(ScheduleDefinition schedule, DateTime nextFire, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleFire>> GetDueAsync(int limit, CancellationToken cancellationToken = default);
    Task UpdateNextFireAsync(string scheduleId, DateTime nextFire, CancellationToken cancellationToken = default);
}
