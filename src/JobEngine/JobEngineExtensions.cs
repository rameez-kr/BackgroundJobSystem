using Microsoft.Extensions.DependencyInjection;

namespace JobEngine;

public static class JobEngineExtensions
{
    public static IServiceCollection AddJobEngine(this IServiceCollection services)
    {
        services.AddSingleton<IJobRegistry, JobRegistry>();
        services.AddScoped<JobContext>();
        services.AddScoped<IJobContext>(sp => sp.GetRequiredService<JobContext>());
        services.AddScoped<IJobExecutor, JobExecutor>();
        services.AddSingleton<IScheduleService, ScheduleService>();
        return services;
    }

    public static IJobRegistry RegisterJob<T>(this IJobRegistry registry, string jobType) where T : class, IJob
    {
        registry.Register(jobType, typeof(T));
        return registry;
    }
}
