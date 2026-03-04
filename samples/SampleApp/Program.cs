using JobEngine;
using JobEngine.AspNetCore;
using SampleApp.Jobs;

var builder = WebApplication.CreateBuilder(args);

// Add background job system (like Hangfire - one line!)
builder.Services.AddBackgroundJobSystem(options =>
{
    options.ConnectionString = "Data Source=./jobs.db";
    options.UseEventDriven = true; // Event-driven, exactly-once, JobIntent + outbox
    // options.RedisConnectionString = "localhost"; // uncomment for distributed workers
});

// Optional: OpenTelemetry for traces and metrics
builder.Services.AddBackgroundJobTelemetry("SampleApp");

// Register your job types
builder.Services.AddScoped<WelcomeEmailJob>();

var app = builder.Build();

// Initialize job registry
await app.UseBackgroundJobRegistryAsync(registry =>
{
    registry.RegisterJob<WelcomeEmailJob>("WelcomeEmailJob");
});

// Add the built-in dashboard at /jobs
app.UseRouting();
app.UseBackgroundJobDashboard("/jobs");
app.MapControllers();

// Sample endpoint: enqueue a job
app.MapPost("/api/send-welcome", async (IJobClient jobClient) =>
{
    var jobId = await jobClient.EnqueueAsync("WelcomeEmailJob", new { email = "user@example.com" });
    return Results.Ok(new { jobId, message = "Welcome email queued" });
});

// Fluent API examples
app.MapPost("/api/fluent/enqueue", async () =>
{
    var jobId = await Job.EnqueueAsync("WelcomeEmailJob", new { email = "fluent@example.com" });
    return Results.Ok(new { jobId, message = "Fluent enqueue" });
});

app.MapPost("/api/fluent/schedule", async () =>
{
    var jobId = await Job.ScheduleAsync("WelcomeEmailJob", TimeSpan.FromMinutes(1));
    return Results.Ok(new { jobId, message = "Scheduled in 1 min" });
});

app.MapPost("/api/fluent/recurring", async () =>
{
    var scheduleId = await Job.RecurringAsync("daily-welcome", "WelcomeEmailJob", Cron.Daily);
    return Results.Ok(new { scheduleId, message = "Recurring daily" });
});

app.MapPost("/api/fluent/chain", async () =>
{
    var jobId = await Job.Chain()
        .Then("WelcomeEmailJob", new { email = "chain1@example.com" })
        .Then("WelcomeEmailJob", new { email = "chain2@example.com" })
        .EnqueueAsync();
    return Results.Ok(new { jobId, message = "Chain enqueued" });
});

app.Run();
