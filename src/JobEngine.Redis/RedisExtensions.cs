using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace JobEngine.Redis;

public static class RedisExtensions
{
    public static IServiceCollection AddRedisJobQueue(this IServiceCollection services, Action<RedisQueueOptions>? configure = null)
    {
        if (configure != null)
            services.Configure(configure);

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RedisQueueOptions>>().Value;
            var config = ConfigurationOptions.Parse(options.ConnectionString);
            return ConnectionMultiplexer.Connect(config);
        });
        services.AddSingleton<IJobQueue, RedisJobQueue>();
        return services;
    }

    public static IServiceCollection AddRedisLeaseService(this IServiceCollection services)
    {
        services.AddSingleton<ILeaseService, RedisLeaseService>();
        return services;
    }
}
