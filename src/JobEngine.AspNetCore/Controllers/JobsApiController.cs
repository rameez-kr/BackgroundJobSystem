using JobEngine;
using JobEngine.Models;
using Microsoft.AspNetCore.Mvc;

namespace JobEngine.AspNetCore.Controllers;

[ApiController]
[Route("jobs/api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly IJobStore _store;
    private readonly IJobQueue _queue;

    public JobsController(IJobStore store, IJobQueue queue)
    {
        _store = store;
        _queue = queue;
    }

    [HttpGet]
    public async Task<IActionResult> GetJobs([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var items = await _store.GetJobsAsync(status, page, pageSize, ct);
        var total = await _store.GetTotalCountAsync(status, ct);
        var dtos = items.Select(ToDto).ToList();
        return Ok(new PagedResult<JobDto>(dtos, total, page, pageSize));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetJob(string id, CancellationToken ct = default)
    {
        var job = await _store.GetByIdAsync(id, ct);
        return job is null ? NotFound() : Ok(ToDto(job));
    }

    [HttpPost]
    public async Task<IActionResult> EnqueueJob([FromBody] EnqueueJobRequest request, CancellationToken ct = default)
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        var record = new JobRecord
        {
            Id = id,
            JobType = request.JobType,
            Payload = request.Payload ?? "{}",
            Status = JobStatus.Queued,
            RetryCount = 0,
            MaxRetries = request.MaxRetries ?? 3,
            CreatedAt = DateTime.UtcNow,
            ScheduledAt = request.ScheduledAt,
        };
        await _store.CreateAsync(record, ct);

        var message = new JobMessage(id, request.JobType, record.Payload, 0, request.ScheduledAt);
        await _queue.EnqueueAsync(message, ct);

        return Ok(new { id, message = "Job queued" });
    }

    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryJob(string id, CancellationToken ct = default)
    {
        var job = await _store.GetByIdAsync(id, ct);
        if (job is null) return NotFound();
        if (job.Status != JobStatus.Failed) return BadRequest("Only failed jobs can be retried");

        job.Status = JobStatus.Queued;
        job.ErrorMessage = null;
        job.StartedAt = null;
        job.CompletedAt = null;
        job.DurationSeconds = null;
        job.RetryCount++;
        await _store.UpdateAsync(job, ct);

        var message = new JobMessage(job.Id, job.JobType, job.Payload, job.RetryCount, job.ScheduledAt);
        await _queue.EnqueueAsync(message, ct);

        return Ok(new { message = "Job queued for retry", jobId = id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteJob(string id, CancellationToken ct = default)
    {
        var job = await _store.GetByIdAsync(id, ct);
        if (job is null) return NotFound();
        await _store.DeleteAsync(id, ct);
        return Ok(new { message = "Job deleted", jobId = id });
    }

    private static JobDto ToDto(JobRecord r) => new(
        r.Id,
        r.JobType,
        r.Payload,
        r.Status.ToString(),
        r.DurationSeconds,
        r.CreatedAt,
        r.ErrorMessage
    );
}

public record EnqueueJobRequest(string JobType, string? Payload = null, int? MaxRetries = null, DateTime? ScheduledAt = null);

public record JobDto(string Id, string JobType, string Payload, string Status, double? DurationSeconds, DateTime CreatedAt, string? ErrorMessage);

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
