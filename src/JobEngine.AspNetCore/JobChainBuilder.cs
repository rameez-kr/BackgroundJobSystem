using System.Text.Json;
using JobEngine.Models;

namespace JobEngine.AspNetCore;

/// <summary>
/// Fluent builder for job chains (DAG). Sequential and parallel steps.
/// </summary>
public class JobChainBuilder
{
    private readonly List<object> _steps = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>
    /// Add a sequential step.
    /// </summary>
    public JobChainBuilder Then(string jobType, object? payload = null)
    {
        _steps.Add(new JobChainStep(jobType, payload));
        return this;
    }

    /// <summary>
    /// Add parallel steps (fan-out). All run concurrently, next Then() waits for all.
    /// </summary>
    public JobChainBuilder Parallel(params (string JobType, object? Payload)[] steps)
    {
        _steps.Add(new JobChainParallelStep(steps.Select(s => new JobChainStep(s.JobType, s.Payload)).ToList()));
        return this;
    }

    /// <summary>
    /// Add parallel steps by job type names.
    /// </summary>
    public JobChainBuilder Parallel(params string[] jobTypes)
    {
        _steps.Add(new JobChainParallelStep(jobTypes.Select(t => new JobChainStep(t, null)).ToList()));
        return this;
    }

    /// <summary>
    /// Enqueue the chain. Creates a ChainJob that executes steps in order.
    /// </summary>
    public Task<string> EnqueueAsync(CancellationToken cancellationToken = default)
    {
        var payload = new { steps = SerializeSteps() };
        return Job.EnqueueAsync("ChainJob", payload, cancellationToken);
    }

    private object SerializeSteps()
    {
        return _steps.Select(s => s switch
        {
            JobChainStep seq => new { type = "sequential", jobType = seq.JobType, payload = seq.Payload },
            JobChainParallelStep par => new { type = "parallel", steps = par.Steps.Select(p => new { jobType = p.JobType, payload = p.Payload }) },
            _ => (object)new { }
        }).ToList();
    }
}
