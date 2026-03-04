using JobEngine.Models;

namespace JobEngine;

/// <summary>
/// Persistence layer for job metadata and history.
/// </summary>
public interface IJobStore
{
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);
    Task<JobRecord?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobRecord>> GetJobsAsync(string? status = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(string? status = null, CancellationToken cancellationToken = default);
    Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default);
    Task CreateAsync(JobRecord job, CancellationToken cancellationToken = default);
    Task UpdateAsync(JobRecord job, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public record DashboardStats(
    int Queued,
    int Processing,
    int Completed,
    int Failed,
    int SucceededToday,
    int FailedToday,
    double AvgDurationSeconds
);
