namespace JobEngine.Events;

/// <summary>
/// Publishes job events to the event log. Event-driven, no polling.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(JobEvent evt, CancellationToken cancellationToken = default);
}
