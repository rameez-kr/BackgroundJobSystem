using System.Collections.Concurrent;
using JobEngine.Events;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class InMemoryEventBus : IEventBus
{
    private readonly ConcurrentDictionary<string, List<Func<JobEvent, CancellationToken, Task>>> _handlers = new();
    private readonly ILogger<InMemoryEventBus> _logger;

    public InMemoryEventBus(ILogger<InMemoryEventBus> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(JobEvent evt, CancellationToken cancellationToken = default)
    {
        var handlers = _handlers.GetOrAdd(evt.EventType, _ => new List<Func<JobEvent, CancellationToken, Task>>());
        lock (handlers)
        {
            foreach (var h in handlers.ToList())
            {
                _ = h(evt, cancellationToken).ContinueWith(t =>
                {
                    if (t.IsFaulted)
                        _logger.LogError(t.Exception, "Event handler failed for {EventType} {JobId}", evt.EventType, evt.JobId);
                }, cancellationToken);
            }
        }
        return Task.CompletedTask;
    }

    public void Subscribe(string eventType, Func<JobEvent, CancellationToken, Task> handler)
    {
        var handlers = _handlers.GetOrAdd(eventType, _ => new List<Func<JobEvent, CancellationToken, Task>>());
        lock (handlers)
        {
            handlers.Add(handler);
        }
    }
}
