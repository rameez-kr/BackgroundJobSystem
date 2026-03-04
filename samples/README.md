# Sample App

Demonstrates how to add BackgroundJobSystem to a Web API (Hangfire-style).

## Run

```bash
cd samples/SampleApp
dotnet run
```

- **Dashboard:** http://localhost:5057/jobs
- **Enqueue job:** `POST http://localhost:5057/api/send-welcome`

## What it does

1. `AddBackgroundJobSystem()` — configures storage, queue, worker
2. `UseBackgroundJobRegistryAsync()` — registers job types
3. `UseBackgroundJobDashboard("/jobs")` — adds the dashboard
4. `IJobClient.EnqueueAsync()` — enqueues jobs from your endpoints
