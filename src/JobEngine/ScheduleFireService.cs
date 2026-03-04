using JobEngine.Events;
using JobEngine.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class ScheduleFireService : BackgroundService
{
    private readonly IScheduleService _scheduleService;
    private readonly IJobIntentStore? _intentStore;
    private readonly IEventPublisher? _eventPublisher;
    private readonly IJobQueue _queue;
    private readonly ILogger<ScheduleFireService> _logger;

    public ScheduleFireService(
        IScheduleService scheduleService,
        IJobQueue queue,
        ILogger<ScheduleFireService> logger,
        IJobIntentStore? intentStore = null,
        IEventPublisher? eventPublisher = null)
    {
        _scheduleService = scheduleService;
        _queue = queue;
        _logger = logger;
        _intentStore = intentStore;
        _eventPublisher = eventPublisher;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Schedule fire service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var due = await _scheduleService.GetDueSchedulesAsync(20, stoppingToken);
                foreach (var fire in due)
                {
                    await FireScheduleAsync(fire, stoppingToken);
                }
                await Task.Delay(due.Count > 0 ? 100 : 2000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Schedule fire error");
                await Task.Delay(5000, stoppingToken);
            }
        }

        _logger.LogInformation("Schedule fire service stopped");
    }

    private async Task FireScheduleAsync(ScheduleFire fire, CancellationToken ct)
    {
        var payload = fire.Payload ?? "{}";
        var jobId = Guid.NewGuid().ToString("N")[..12];

        if (_intentStore != null && _eventPublisher != null)
        {
            var intent = new JobIntent(
                jobId,
                fire.TenantId,
                fire.JobType,
                fire.JobType,
                payload,
                null,
                0,
                "default",
                DateTime.UtcNow,
                fire.FireTime,
                JobIntentStatus.Scheduled,
                1
            );
            await _intentStore.CreateIntentAsync(intent, ct);
            await _eventPublisher.PublishAsync(new JobCreatedEvent(
                Guid.NewGuid().ToString("N"),
                jobId,
                fire.TenantId,
                DateTime.UtcNow,
                fire.JobType,
                null,
                0,
                "default"
            ), ct);
            await _eventPublisher.PublishAsync(new JobScheduledEvent(
                Guid.NewGuid().ToString("N"),
                jobId,
                fire.TenantId,
                DateTime.UtcNow,
                fire.FireTime
            ), ct);
        }
        else
        {
            var message = new JobMessage(jobId, fire.JobType, payload, 0, fire.FireTime);
            await _queue.EnqueueAsync(message, ct);
        }

        var nextFire = _scheduleService.GetNextFireTime(fire.CronExpression, fire.FireTime, fire.Timezone);
        if (nextFire == null)
            nextFire = fire.FireTime.AddDays(1);
        await _scheduleService.UpdateNextFireAsync(fire.ScheduleId, nextFire.Value, ct);

        _logger.LogDebug("Fired schedule {ScheduleId} for {JobType}", fire.ScheduleId, fire.JobType);
    }
}