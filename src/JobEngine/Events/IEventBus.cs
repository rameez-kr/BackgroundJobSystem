using JobEngine.Events;

namespace JobEngine;

/// <summary>
/// In-process or distributed event bus for job events.
/// Outbox relay publishes here; Dispatcher subscribes.
/// </summary>
public interface IEventBus
{
    Task PublishAsync(JobEvent evt, CancellationToken cancellationToken = default);
    void Subscribe(string eventType, Func<JobEvent, CancellationToken, Task> handler);
}
