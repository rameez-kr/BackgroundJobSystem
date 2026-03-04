using JobEngine.Models;

namespace JobEngine;

/// <summary>
/// Executes jobs and updates their status.
/// </summary>
public interface IJobExecutor
{
    Task ExecuteAsync(JobMessage message, CancellationToken cancellationToken = default);
}
