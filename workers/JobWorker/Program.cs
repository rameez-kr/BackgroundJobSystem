using JobEngine;
using JobEngine.Redis;
using JobEngine.Storage;
using JobWorker;
using JobWorker.Jobs;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddJobEngine();
builder.Services.AddSqliteJobStore(options =>
{
    options.ConnectionString = builder.Configuration.GetValue<string>("JobStore:ConnectionString") ?? "Data Source=jobs.db";
});

var redisConnection = builder.Configuration.GetValue<string>("Redis:ConnectionString");
if (!string.IsNullOrEmpty(redisConnection))
{
    builder.Services.AddRedisJobQueue(options =>
    {
        options.ConnectionString = redisConnection;
        options.QueueKey = builder.Configuration.GetValue<string>("Redis:QueueKey") ?? "backgroundjobs:queue";
    });
}
else
{
    builder.Services.AddSingleton<IJobQueue, InMemoryJobQueue>();
}

builder.Services.AddScoped<SendEmailJob>();
builder.Services.AddScoped<ProcessOrderJob>();
builder.Services.AddScoped<CleanupJob>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var registry = scope.ServiceProvider.GetRequiredService<IJobRegistry>();
    registry.RegisterJob<SendEmailJob>("SendEmailJob");
    registry.RegisterJob<ProcessOrderJob>("ProcessOrderJob");
    registry.RegisterJob<CleanupJob>("CleanupJob");

    var store = scope.ServiceProvider.GetRequiredService<IJobStore>();
    await store.EnsureCreatedAsync();
}

host.Run();
