# BackgroundJobSystem

A developer-friendly background job system for .NET. Add the package, configure in one line, get a built-in dashboard and simple job API — similar to Hangfire but simpler and more flexible.

## Quick Start (Hangfire-style)

**1. Add the package to your Web API**

```bash
dotnet add package JobEngine.AspNetCore
# Or add project reference: <ProjectReference Include="path/to/JobEngine.AspNetCore.csproj" />
```

**2. Configure in Program.cs (3 lines)**

```csharp
using JobEngine;
using JobEngine.AspNetCore;
using MyApp.Jobs;

var builder = WebApplication.CreateBuilder(args);

// Add background jobs
builder.Services.AddBackgroundJobSystem(options =>
{
    options.ConnectionString = "Data Source=./jobs.db";
    // options.RedisConnectionString = "localhost"; // for distributed workers
});
builder.Services.AddScoped<WelcomeEmailJob>();

var app = builder.Build();

// Register your job types
await app.UseBackgroundJobRegistryAsync(registry =>
{
    registry.RegisterJob<WelcomeEmailJob>("WelcomeEmailJob");
});

app.UseRouting();
app.UseBackgroundJobDashboard("/jobs");  // Dashboard at /jobs
app.MapControllers();

app.Run();
```

**3. Enqueue jobs from your code**

```csharp
// Inject IJobClient
app.MapPost("/api/send-welcome", async (IJobClient jobClient) =>
{
    var jobId = await jobClient.EnqueueAsync("WelcomeEmailJob", new { email = "user@example.com" });
    return Results.Ok(new { jobId });
});

// Or use static API (fire-and-forget)
JobClient.Enqueue("WelcomeEmailJob", new { email = "user@example.com" });
```

**4. Open the dashboard** — http://localhost:5057/jobs

---

## Why Better Than Hangfire?

| Feature | BackgroundJobSystem | Hangfire |
|---------|---------------------|----------|
| Setup | 1 line + 2 lines for dashboard | Multiple config steps |
| Dashboard | Built-in, no extra setup | Requires separate config |
| Job API | `jobClient.EnqueueAsync(...)` | `BackgroundJob.Enqueue(...)` |
| Storage | SQLite by default (zero config) | Requires SQL Server |
| Distributed | Redis (optional) | Redis or SQL Server |
| Dependencies | Minimal | Heavier |

---

## Project Structure

```
BackgroundJobSystem/
├── src/
│   ├── JobEngine/              # Core job engine
│   ├── JobEngine.AspNetCore/   # Main package (AddBackgroundJobSystem)
│   ├── JobEngine.Redis/        # Redis queue
│   └── JobEngine.Storage/      # SQLite persistence
├── workers/
│   └── JobWorker/              # Standalone worker (for Redis)
└── samples/
    └── SampleApp/              # Example integration
```

---

## Creating a Job

```csharp
public class MyJob : IJob
{
    private readonly ILogger<MyJob> _logger;

    public MyJob(ILogger<MyJob> logger) => _logger = logger;

    public Task ExecuteAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Job executed");
        return Task.CompletedTask;
    }
}
```

---

## Configuration Options

```csharp
builder.Services.AddBackgroundJobSystem(options =>
{
    options.DashboardPath = "/jobs";           // Dashboard URL
    options.ConnectionString = "Data Source=./jobs.db";
    options.RedisConnectionString = "localhost"; // For distributed workers
    options.RedisQueueKey = "myapp:jobs";
    options.RunWorkerInProcess = true;         // Run worker in same process (when no Redis)
});
```

---

## Distributed Workers (Redis)

For multiple worker processes:

1. Set `RedisConnectionString` in options
2. Run the worker: `dotnet run --project workers/JobWorker/JobWorker.csproj`
3. Register your jobs in the worker's Program.cs too

---

## License

MIT
