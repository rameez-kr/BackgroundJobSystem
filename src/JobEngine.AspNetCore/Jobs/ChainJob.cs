using System.Text.Json;
using JobEngine;

namespace JobEngine.AspNetCore.Jobs;

/// <summary>
/// Built-in job that executes a chain of steps sequentially or in parallel.
/// Runs each step in-process with the step's payload set in JobContext.
/// </summary>
internal class ChainJob : IJob
{
    private readonly IJobRegistry _registry;
    private readonly IJobContext _context;
    private readonly IServiceProvider _scope;

    public ChainJob(IJobRegistry registry, IJobContext context, IServiceProvider scope)
    {
        _registry = registry;
        _context = context;
        _scope = scope;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var doc = JsonDocument.Parse(_context.Payload);
        var steps = doc.RootElement.GetProperty("steps");
        foreach (var step in steps.EnumerateArray())
        {
            var type = step.GetProperty("type").GetString();
            if (type == "sequential")
            {
                await RunStepAsync(step, cancellationToken);
            }
            else if (type == "parallel")
            {
                var parallelSteps = step.GetProperty("steps");
                var tasks = new List<Task>();
                foreach (var ps in parallelSteps.EnumerateArray())
                {
                    tasks.Add(RunParallelStepAsync(ps, cancellationToken));
                }
                await Task.WhenAll(tasks);
            }
        }
    }

    private Task RunStepAsync(JsonElement step, CancellationToken ct)
    {
        var jobType = step.GetProperty("jobType").GetString()!;
        var payload = "{}";
        if (step.TryGetProperty("payload", out var p) && p.ValueKind != JsonValueKind.Null && p.ValueKind != JsonValueKind.Undefined)
            payload = p.GetRawText();
        _context.Payload = payload;
        var job = _registry.CreateJob(jobType, _scope);
        if (job == null) throw new InvalidOperationException($"Job type not found: {jobType}");
        return job.ExecuteAsync(ct);
    }

    private Task RunParallelStepAsync(JsonElement ps, CancellationToken ct) => RunStepAsync(ps, ct);
}
