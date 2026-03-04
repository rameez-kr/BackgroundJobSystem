using System.Collections.Concurrent;
using JobEngine.Models;

namespace JobEngine;

/// <summary>
/// In-memory job queue for development/testing when Redis is not available.
/// </summary>
public class InMemoryJobQueue : IJobQueue
{
    private readonly ConcurrentQueue<JobMessage> _queue = new();

    public Task EnqueueAsync(JobMessage message, CancellationToken cancellationToken = default)
    {
        _queue.Enqueue(message);
        return Task.CompletedTask;
    }

    public Task<JobMessage?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        return _queue.TryDequeue(out var message) ? Task.FromResult<JobMessage?>(message) : Task.FromResult<JobMessage?>(null);
    }
}
