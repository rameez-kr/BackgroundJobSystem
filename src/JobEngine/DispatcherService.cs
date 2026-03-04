using JobEngine.Events;
using JobEngine.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class DispatcherService : BackgroundService
{
    private readonly IJobIntentStore _intentStore;
    private readonly IJobQueue _queue;
    private readonly IEventPublisher _eventPublisher;
    private readonly IEventBus _eventBus;
    private readonly ILogger<DispatcherService> _logger;

    public DispatcherService(
        IJobIntentStore intentStore,
        IJobQueue queue,
        IEventPublisher eventPublisher,
        IEventBus eventBus,
        ILogger<DispatcherService> logger)
    {
        _intentStore = intentStore;
        _queue = queue;
        _eventPublisher = eventPublisher;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _eventBus.Subscribe("JobCreated", OnJobCreatedAsync);
        _eventBus.Subscribe("JobScheduled", OnJobScheduledAsync);

        _logger.LogInformation("Dispatcher started, subscribed to JobCreated and JobScheduled");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var intents = await _intentStore.GetEligibleIntentsAsync(null, 20, stoppingToken);
                foreach (var intent in intents)
                {
                    await DispatchIntentAsync(intent, stoppingToken);
                }
                await Task.Delay(intents.Count > 0 ? 100 : 2000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dispatcher poll error");
                await Task.Delay(5000, stoppingToken);
            }
        }

        _logger.LogInformation("Dispatcher stopped");
    }

    private async Task OnJobCreatedAsync(JobEvent evt, CancellationToken ct)
    {
        if (evt is not JobCreatedEvent created) return;
        var intent = await _intentStore.GetIntentAsync(created.JobId, ct);
        if (intent != null)
            await DispatchIntentAsync(intent, ct);
    }

    private async Task OnJobScheduledAsync(JobEvent evt, CancellationToken ct)
    {
        if (evt is not JobScheduledEvent scheduled) return;
        var intent = await _intentStore.GetIntentAsync(scheduled.JobId, ct);
        if (intent != null && intent.ScheduleTime <= DateTime.UtcNow)
            await DispatchIntentAsync(intent, ct);
    }

    private async Task DispatchIntentAsync(JobIntent intent, CancellationToken ct)
    {
        var attempts = await _intentStore.GetAttemptsForJobAsync(intent.JobId, ct);
        var attemptNo = attempts.Count + 1;
        var attemptId = Guid.NewGuid().ToString("N")[..16];

        var attempt = new JobAttempt(
            attemptId,
            intent.JobId,
            attemptNo,
            JobAttemptStatus.Enqueued,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            intent.TenantId
        );
        await _intentStore.CreateAttemptAsync(attempt, ct);
        await _intentStore.UpdateIntentStatusAsync(intent.JobId, JobIntentStatus.Enqueued, ct);

        await _eventPublisher.PublishAsync(new JobEnqueuedEvent(
            Guid.NewGuid().ToString("N"),
            intent.JobId,
            attemptId,
            intent.TenantId,
            DateTime.UtcNow
        ), ct);

        var message = new JobMessage(
            intent.JobId,
            intent.HandlerType,
            intent.PayloadRef,
            0,
            intent.ScheduleTime,
            attemptId,
            intent.TenantId
        );
        await _queue.EnqueueAsync(message, ct);

        _logger.LogDebug("Dispatched job {JobId} attempt {AttemptId}", intent.JobId, attemptId);
    }
}
