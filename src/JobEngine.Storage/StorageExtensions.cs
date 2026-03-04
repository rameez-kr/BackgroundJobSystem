using Microsoft.Extensions.DependencyInjection;

namespace JobEngine.Storage;

public static class StorageExtensions
{
    public static IServiceCollection AddSqliteJobStore(this IServiceCollection services, Action<JobStoreOptions>? configure = null)
    {
        if (configure != null)
            services.Configure(configure);
        services.AddSingleton<IJobStore, SqliteJobStore>();
        return services;
    }

    public static IServiceCollection AddSqliteJobIntentStore(this IServiceCollection services)
    {
        services.AddSingleton<IJobIntentStore, SqliteJobIntentStore>();
        return services;
    }

    public static IServiceCollection AddSqliteOutboxStore(this IServiceCollection services)
    {
        services.AddSingleton<IOutboxStore, SqliteOutboxStore>();
        return services;
    }

    public static IServiceCollection AddSqliteScheduleStore(this IServiceCollection services)
    {
        services.AddSingleton<IScheduleStore, SqliteScheduleStore>();
        return services;
    }
}
