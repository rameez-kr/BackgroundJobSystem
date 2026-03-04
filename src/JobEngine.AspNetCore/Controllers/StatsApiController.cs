using JobEngine;
using Microsoft.AspNetCore.Mvc;

namespace JobEngine.AspNetCore.Controllers;

[ApiController]
[Route("jobs/api/[controller]")]
public class StatsController : ControllerBase
{
    private readonly IJobStore _store;

    public StatsController(IJobStore store) => _store = store;

    [HttpGet]
    public async Task<IActionResult> GetStats(CancellationToken ct = default)
    {
        var stats = await _store.GetStatsAsync(ct);
        return Ok(new
        {
            stats.Queued,
            stats.Processing,
            stats.Completed,
            stats.Failed,
            stats.SucceededToday,
            stats.FailedToday,
            stats.AvgDurationSeconds,
        });
    }
}
