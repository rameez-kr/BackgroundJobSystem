namespace JobEngine;

/// <summary>
/// Interface for background jobs that can be scheduled and executed.
/// </summary>
public interface IJob
{
    /// <summary>
    /// Executes the job asynchronously.
    /// </summary>
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}
