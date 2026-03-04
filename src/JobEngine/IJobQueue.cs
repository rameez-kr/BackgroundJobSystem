using JobEngine.Models;

namespace JobEngine;

/// <summary>
/// Abstraction for the distributed job queue.
/// </summary>
public interface IJobQueue
{
    Task EnqueueAsync(JobMessage message, CancellationToken cancellationToken = default);
    Task<JobMessage?> DequeueAsync(CancellationToken cancellationToken = default);
}
