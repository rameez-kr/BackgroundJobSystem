namespace JobEngine;

public class JobRegistry : IJobRegistry
{
    private readonly Dictionary<string, Type> _registry = new();

    public JobRegistry() { }

    public void Register(string jobType, Type jobImplementation)
    {
        if (!typeof(IJob).IsAssignableFrom(jobImplementation))
            throw new ArgumentException($"Type must implement IJob", nameof(jobImplementation));
        _registry[jobType] = jobImplementation;
    }

    public IJob? CreateJob(string jobType, IServiceProvider scope)
    {
        if (!_registry.TryGetValue(jobType, out var type))
            return null;
        return (IJob?)scope.GetService(type);
    }

    public bool IsRegistered(string jobType) => _registry.ContainsKey(jobType);
}
