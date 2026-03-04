using System.Diagnostics;
using JobEngine.Events;
using JobEngine.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JobEngine;

public class JobExecutor : IJobExecutor
{
    private readonly IJobRegistry _registry;
    private readonly IJobStore _store;
    private readonly IJobIntentStore? _intentStore;
    private readonly ILeaseService? _leaseService;
    private readonly IEventPublisher? _eventPublisher;
    private readonly IServiceProvider _scope;
    private readonly ILogger<JobExecutor> _logger;
    private static readonly string WorkerId = Guid.NewGuid().ToString("N")[..8];

    public JobExecutor(
        IJobRegistry registry,
        IJobStore store,
        IServiceProvider scope,
        ILogger<JobExecutor> logger)
    {
        _registry = registry;
        _store = store;
        _scope = scope;
        _logger = logger;
        _intentStore = scope.GetService<IJobIntentStore>();
        _leaseService = scope.GetService<ILeaseService>();
        _eventPublisher = scope.GetService<IEventPublisher>();
    }

    public async Task ExecuteAsync(JobMessage message, CancellationToken cancellationToken = default)
    {
        var ctx = _scope.GetService<JobContext>();
        if (ctx != null) ctx.Payload = message.Payload;

        var job = _registry.CreateJob(message.JobType, _scope);
        if (job is null)
        {
            if (message.AttemptId != null && _intentStore != null && _eventPublisher != null)
                await FailAttemptAsync(message.Id, message.AttemptId, message.TenantId, $"Unknown job type: {message.JobType}", cancellationToken);
            else
                await FailJobAsync(message.Id, $"Unknown job type: {message.JobType}", cancellationToken);
            return;
        }

        if (message.AttemptId != null && _intentStore != null && _leaseService != null && _eventPublisher != null)
        {
            await ExecuteEventDrivenAsync(message, job, cancellationToken);
            return;
        }

        var record = await _store.GetByIdAsync(message.Id, cancellationToken);
        if (record is null)
        {
            _logger.LogWarning("Job {JobId} not found in store", message.Id);
            return;
        }

        record.Status = JobStatus.Processing;
        record.StartedAt = DateTime.UtcNow;
        await _store.UpdateAsync(record, cancellationToken);

        var sw = Stopwatch.StartNew();
        try
        {
            await job.ExecuteAsync(cancellationToken);
            sw.Stop();

            record.Status = JobStatus.Completed;
            record.CompletedAt = DateTime.UtcNow;
            record.DurationSeconds = sw.Elapsed.TotalSeconds;
            record.ErrorMessage = null;
            await _store.UpdateAsync(record, cancellationToken);

            _logger.LogInformation("Job {JobId} ({JobType}) completed in {Duration}ms", message.Id, message.JobType, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            await FailJobAsync(message.Id, ex.Message, cancellationToken, record, sw.Elapsed.TotalSeconds);
            _logger.LogError(ex, "Job {JobId} ({JobType}) failed: {Error}", message.Id, message.JobType, ex.Message);
        }
    }

    private async Task ExecuteEventDrivenAsync(JobMessage message, IJob job, CancellationToken ct)
    {
        var leaseDuration = TimeSpan.FromSeconds(60);
        var lease = await _leaseService!.AcquireAsync(message.AttemptId!, WorkerId, leaseDuration, ct);
        if (lease is null)
        {
            _logger.LogWarning("Could not acquire lease for attempt {AttemptId}", message.AttemptId);
            return;
        }

        var attempt = await _intentStore!.GetAttemptAsync(message.AttemptId!, ct);
        if (attempt is null)
        {
            _logger.LogWarning("Attempt {AttemptId} not found", message.AttemptId);
            return;
        }

        var updated = attempt with
        {
            Status = JobAttemptStatus.Running,
            LeaseToken = lease.FencingToken,
            LeaseExpiry = lease.Expiry,
            WorkerId = WorkerId,
            StartedAt = DateTime.UtcNow
        };
        await _intentStore.UpdateAttemptAsync(updated, ct);

        await _eventPublisher!.PublishAsync(new JobRunningEvent(
            Guid.NewGuid().ToString("N"),
            message.Id,
            message.AttemptId!,
            message.TenantId,
            DateTime.UtcNow,
            lease.FencingToken
        ), ct);

        var sw = Stopwatch.StartNew();
        try
        {
            await job.ExecuteAsync(ct);
            sw.Stop();

            var succeeded = updated with
            {
                Status = JobAttemptStatus.Succeeded,
                FinishedAt = DateTime.UtcNow,
                OutputRef = null
            };
            await _intentStore.UpdateAttemptAsync(succeeded, ct);

            await _eventPublisher.PublishAsync(new JobSucceededEvent(
                Guid.NewGuid().ToString("N"),
                message.Id,
                message.AttemptId!,
                message.TenantId,
                DateTime.UtcNow,
                sw.Elapsed.TotalSeconds,
                null
            ), ct);

            _logger.LogInformation("Job {JobId} attempt {AttemptId} succeeded in {Duration}ms", message.Id, message.AttemptId, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            await FailAttemptAsync(message.Id, message.AttemptId!, message.TenantId, ex.Message, ct, "EXCEPTION");
            _logger.LogError(ex, "Job {JobId} attempt {AttemptId} failed: {Error}", message.Id, message.AttemptId, ex.Message);
        }
        finally
        {
            await _leaseService.ReleaseAsync(message.AttemptId!, lease.FencingToken, ct);
        }
    }

    private async Task FailAttemptAsync(string jobId, string attemptId, string? tenantId, string error, CancellationToken ct, string errorCode = "FAILED")
    {
        var attempt = await _intentStore!.GetAttemptAsync(attemptId, ct);
        if (attempt is null) return;

        var failed = attempt with
        {
            Status = JobAttemptStatus.Failed,
            FinishedAt = DateTime.UtcNow,
            ErrorCode = errorCode,
            ErrorMessage = error
        };
        await _intentStore.UpdateAttemptAsync(failed, ct);

        await _eventPublisher!.PublishAsync(new JobFailedEvent(
            Guid.NewGuid().ToString("N"),
            jobId,
            attemptId,
            tenantId,
            DateTime.UtcNow,
            errorCode,
            error
        ), ct);
    }

    private async Task FailJobAsync(string id, string error, CancellationToken ct, JobRecord? record = null, double? durationSeconds = null)
    {
        record ??= await _store.GetByIdAsync(id, ct);
        if (record is null) return;

        record.Status = JobStatus.Failed;
        record.CompletedAt = DateTime.UtcNow;
        record.ErrorMessage = error;
        record.DurationSeconds = durationSeconds;
        await _store.UpdateAsync(record, ct);
    }
}
