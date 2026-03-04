using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace JobEngine.Events;

public class EventPublisher : IEventPublisher
{
    private readonly IOutboxStore _outbox;
    private readonly ILogger<EventPublisher> _logger;

    public EventPublisher(IOutboxStore outbox, ILogger<EventPublisher> logger)
    {
        _outbox = outbox;
        _logger = logger;
    }

    public async Task PublishAsync(JobEvent evt, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(evt);
        var entry = new OutboxEntry(Guid.NewGuid().ToString("N"), evt.EventType, payload, DateTime.UtcNow);
        await _outbox.AppendAsync(entry, cancellationToken);
        _logger.LogDebug("Event {EventType} for job {JobId} written to outbox", evt.EventType, evt.JobId);
    }
}
