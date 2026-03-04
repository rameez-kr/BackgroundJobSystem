using System.Text.Json;
using JobEngine;
using JobEngine.Events;
using JobEngine.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JobEngine.AspNetCore;

internal class JobClientImpl : IJobClient
{
    private readonly IJobStore _store;
    private readonly IJobQueue _queue;
    private readonly IJobIntentStore? _intentStore;
    private readonly IEventPublisher? _eventPublisher;
    private readonly IScheduleService? _scheduleService;
    private readonly BackgroundJobOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public JobClientImpl(IJobStore store, IJobQueue queue, IOptions<BackgroundJobOptions> options, IServiceProvider services)
    {
        _store = store;
        _queue = queue;
        _options = options.Value;
        _intentStore = _options.UseEventDriven ? services.GetService<IJobIntentStore>() : null;
        _eventPublisher = _options.UseEventDriven ? services.GetService<IEventPublisher>() : null;
        _scheduleService = services.GetService<IScheduleService>();
    }

    public async Task<string> EnqueueAsync(string jobType, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        return await EnqueueCoreAsync(jobType, null, payload, maxRetries, tenantId ?? _options.DefaultTenantId, idempotencyKey, cancellationToken);
    }

    public async Task<string> ScheduleAsync(string jobType, DateTime scheduledAt, object? payload = null, int maxRetries = 3, string? tenantId = null, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        return await EnqueueCoreAsync(jobType, scheduledAt, payload, maxRetries, tenantId ?? _options.DefaultTenantId, idempotencyKey, cancellationToken);
    }

    private async Task<string> EnqueueCoreAsync(string jobType, DateTime? scheduledAt, object? payload, int maxRetries, string tenantId, string? idempotencyKey, CancellationToken ct)
    {
        var payloadJson = payload is null ? "{}" : JsonSerializer.Serialize(payload, JsonOptions);
        var id = Guid.NewGuid().ToString("N")[..12];

        if (_options.UseEventDriven && _intentStore != null && _eventPublisher != null)
        {
            if (idempotencyKey != null && await _intentStore.DedupeExistsAsync(tenantId, idempotencyKey, ct))
            {
                var dedupeJobId = await _intentStore.GetJobIdByDedupeKeyAsync(tenantId, idempotencyKey, ct);
                if (dedupeJobId != null) return dedupeJobId;
            }

            var status = scheduledAt.HasValue ? JobIntentStatus.Scheduled : JobIntentStatus.Created;
            var intent = new JobIntent(
                id,
                tenantId,
                jobType,
                jobType,
                payloadJson,
                idempotencyKey,
                0,
                "default",
                DateTime.UtcNow,
                scheduledAt,
                status,
                1
            );
            await _intentStore.CreateIntentAsync(intent, ct);
            if (idempotencyKey != null)
                await _intentStore.RecordDedupeAsync(tenantId, idempotencyKey, id, ct);

            await _eventPublisher.PublishAsync(new JobCreatedEvent(
                Guid.NewGuid().ToString("N"),
                id,
                tenantId,
                DateTime.UtcNow,
                jobType,
                idempotencyKey,
                0,
                "default"
            ), ct);

            if (scheduledAt.HasValue)
            {
                await _eventPublisher.PublishAsync(new JobScheduledEvent(
                    Guid.NewGuid().ToString("N"),
                    id,
                    tenantId,
                    DateTime.UtcNow,
                    scheduledAt.Value
                ), ct);
            }

            return id;
        }

        var record = new JobRecord
        {
            Id = id,
            JobType = jobType,
            Payload = payloadJson,
            Status = JobStatus.Queued,
            RetryCount = 0,
            MaxRetries = maxRetries,
            CreatedAt = DateTime.UtcNow,
            ScheduledAt = scheduledAt,
        };
        await _store.CreateAsync(record, ct);

        var message = new JobMessage(id, jobType, payloadJson, 0, scheduledAt);
        await _queue.EnqueueAsync(message, ct);

        return id;
    }

    public async Task<string> RecurringAsync(string scheduleId, string jobType, string cronExpression, object? payload = null, string? timezone = null, string? tenantId = null, CancellationToken cancellationToken = default)
    {
        if (_scheduleService == null)
            throw new InvalidOperationException("Recurring jobs require schedule store. Ensure UseEventDriven=true and AddSqliteScheduleStore() is called.");
        var payloadJson = payload is null ? "{}" : JsonSerializer.Serialize(payload, JsonOptions);
        var schedule = new ScheduleDefinition(scheduleId, tenantId ?? _options.DefaultTenantId, cronExpression, timezone, jobType, payloadJson);
        return await _scheduleService.RegisterScheduleAsync(schedule, cancellationToken);
    }
}
