using System.Text.Json;
using JobEngine.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class OutboxRelayService : BackgroundService
{
    private readonly IOutboxStore _outbox;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OutboxRelayService> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public OutboxRelayService(IOutboxStore outbox, IEventBus eventBus, ILogger<OutboxRelayService> logger)
    {
        _outbox = outbox;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox relay started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var batch = await _outbox.GetUnpublishedAsync(50, stoppingToken);
                foreach (var entry in batch)
                {
                    try
                    {
                        var evt = DeserializeEvent(entry.EventType, entry.Payload);
                        if (evt != null)
                        {
                            await _eventBus.PublishAsync(evt, stoppingToken);
                            await _outbox.MarkPublishedAsync(entry.OutboxId, stoppingToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to relay outbox entry {OutboxId}", entry.OutboxId);
                    }
                }
                await Task.Delay(batch.Count > 0 ? 100 : 1000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox relay error");
                await Task.Delay(5000, stoppingToken);
            }
        }

        _logger.LogInformation("Outbox relay stopped");
    }

    private static JobEvent? DeserializeEvent(string eventType, string payload)
    {
        return eventType switch
        {
            "JobCreated" => JsonSerializer.Deserialize<JobCreatedEvent>(payload, JsonOptions),
            "JobScheduled" => JsonSerializer.Deserialize<JobScheduledEvent>(payload, JsonOptions),
            "JobEnqueued" => JsonSerializer.Deserialize<JobEnqueuedEvent>(payload, JsonOptions),
            "JobDispatched" => JsonSerializer.Deserialize<JobDispatchedEvent>(payload, JsonOptions),
            "JobRunning" => JsonSerializer.Deserialize<JobRunningEvent>(payload, JsonOptions),
            "JobSucceeded" => JsonSerializer.Deserialize<JobSucceededEvent>(payload, JsonOptions),
            "JobFailed" => JsonSerializer.Deserialize<JobFailedEvent>(payload, JsonOptions),
            "JobCancelled" => JsonSerializer.Deserialize<JobCancelledEvent>(payload, JsonOptions),
            _ => null
        };
    }
}
