using JobEngine;
using JobEngine.AspNetCore.Dashboard;
using JobEngine.Events;
using JobEngine.Redis;
using JobEngine.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace JobEngine.AspNetCore;

public static class BackgroundJobExtensions
{
    /// <summary>
    /// Add the background job system. Call this in Program.cs before building the app.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddBackgroundJobSystem(options =>
    /// {
    ///     options.ConnectionString = "Data Source=jobs.db";
    ///     options.RedisConnectionString = "localhost"; // optional, for distributed workers
    ///     options.UseEventDriven = true; // event-driven, exactly-once
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddBackgroundJobSystem(this IServiceCollection services, Action<BackgroundJobOptions>? configure = null)
    {
        var options = new BackgroundJobOptions();
        configure?.Invoke(options);
        services.Configure<BackgroundJobOptions>(o =>
        {
            o.ConnectionString = options.ConnectionString;
            o.RedisConnectionString = options.RedisConnectionString;
            o.RedisQueueKey = options.RedisQueueKey;
            o.RunWorkerInProcess = options.RunWorkerInProcess;
            o.UseEventDriven = options.UseEventDriven;
            o.DefaultTenantId = options.DefaultTenantId;
        });

        services.AddJobEngine();
        services.AddSqliteJobStore(o => o.ConnectionString = options.ConnectionString);

        if (options.UseEventDriven)
        {
            services.AddSqliteJobIntentStore();
            services.AddSqliteOutboxStore();
            services.AddSqliteScheduleStore();
            services.AddSingleton<IEventPublisher, EventPublisher>();
            services.AddSingleton<IEventBus, InMemoryEventBus>();
            services.AddHostedService<OutboxRelayService>();
            services.AddHostedService<DispatcherService>();
            services.AddHostedService<ScheduleFireService>();
            if (!string.IsNullOrEmpty(options.RedisConnectionString))
                services.AddRedisLeaseService();
            else
                services.AddSingleton<ILeaseService, InMemoryLeaseService>();
        }

        if (!string.IsNullOrEmpty(options.RedisConnectionString))
        {
            services.AddRedisJobQueue(o =>
            {
                o.ConnectionString = options.RedisConnectionString;
                o.QueueKey = options.RedisQueueKey;
            });
        }
        else
        {
            services.AddSingleton<IJobQueue, InMemoryJobQueue>();
        }

        services.AddSingleton<IJobClient, JobClientImpl>();
        services.AddScoped<Jobs.ChainJob>();
        services.AddControllers().AddApplicationPart(typeof(BackgroundJobExtensions).Assembly);

        if (options.RunWorkerInProcess && string.IsNullOrEmpty(options.RedisConnectionString))
        {
            services.AddHostedService<Worker>();
        }

        return services;
    }

    /// <summary>
    /// Use the built-in job dashboard. Call after UseRouting(), before MapControllers().
    /// </summary>
    /// <example>
    /// <code>
    /// app.UseBackgroundJobDashboard("/jobs");
    /// </code>
    /// </example>
    public static IApplicationBuilder UseBackgroundJobDashboard(this IApplicationBuilder app, string path = "/jobs")
    {
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase))
            {
                var basePath = path.TrimEnd('/');
                if (context.Request.Path.Value == basePath || context.Request.Path.Value == basePath + "/")
                {
                    context.Response.ContentType = "text/html; charset=utf-8";
                    var html = DashboardHtml.GetHtml(basePath);
                    await context.Response.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes(html), context.RequestAborted);
                    return;
                }
                if (context.Request.Path.StartsWithSegments(basePath + "/api"))
                {
                    await next();
                    return;
                }
            }
            await next();
        });
        return app;
    }

    /// <summary>
    /// Initialize job registry with your job types. Call after app.Build(), before app.Run().
    /// </summary>
    public static async Task UseBackgroundJobRegistryAsync(this WebApplication app, Action<IJobRegistry> registerJobs)
    {
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var registry = sp.GetRequiredService<IJobRegistry>();
        registerJobs(registry);
        registry.Register("ChainJob", typeof(Jobs.ChainJob));
        await sp.GetRequiredService<IJobStore>().EnsureCreatedAsync();

        var intentStore = sp.GetService<IJobIntentStore>();
        if (intentStore != null)
            await intentStore.EnsureCreatedAsync();

        var outboxStore = sp.GetService<IOutboxStore>();
        if (outboxStore != null)
            await outboxStore.EnsureCreatedAsync();

        var scheduleStore = sp.GetService<IScheduleStore>();
        if (scheduleStore != null)
            await scheduleStore.EnsureCreatedAsync();

        BackgroundJobServiceProvider.ServiceProvider = app.Services;
    }
}
