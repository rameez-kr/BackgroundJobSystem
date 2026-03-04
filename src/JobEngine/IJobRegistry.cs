namespace JobEngine;

/// <summary>
/// Resolves job type names to IJob implementations.
/// </summary>
public interface IJobRegistry
{
    void Register(string jobType, Type jobImplementation);
    IJob? CreateJob(string jobType, IServiceProvider scope);
    bool IsRegistered(string jobType);
}
