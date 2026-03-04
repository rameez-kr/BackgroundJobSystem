namespace JobEngine;

/// <summary>
/// Context for the currently executing job. Injected into jobs that need payload/context.
/// </summary>
public interface IJobContext
{
    /// <summary>
    /// Raw JSON payload for the current job.
    /// </summary>
    string Payload { get; set; }
}
