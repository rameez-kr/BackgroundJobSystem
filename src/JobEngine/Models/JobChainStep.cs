namespace JobEngine.Models;

/// <summary>
/// A step in a job chain. Can be sequential or parallel.
/// </summary>
public record JobChainStep(string JobType, object? Payload = null);

/// <summary>
/// A group of steps that run in parallel (fan-out).
/// </summary>
public record JobChainParallelStep(IReadOnlyList<JobChainStep> Steps);
