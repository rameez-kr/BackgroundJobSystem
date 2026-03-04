# BackgroundJobSystem

Hangfire alternative: distributed job scheduling, retries, workers, and monitoring dashboard. Built with .NET Core, Redis/Service Bus, and Angular.

## Project Structure

```
BackgroundJobSystem/
├── src/
│   ├── JobEngine/              # Core job types, executor, scheduler
│   ├── JobEngine.Redis/        # Redis queue implementation
│   ├── JobEngine.ServiceBus/   # Azure Service Bus implementation
│   ├── JobEngine.Storage/      # PostgreSQL persistence
│   └── JobEngine.Api/          # REST API for dashboard
├── workers/
│   └── JobWorker/              # Distributed worker process
├── dashboard/
│   └── angular-dashboard/     # Angular monitoring UI
└── BackgroundJobSystem.sln
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/) (for Angular dashboard)
- [Redis](https://redis.io/) (for job queue)

## Getting Started

### Build .NET Solution

```bash
dotnet build
```

### Run API

```bash
dotnet run --project src/JobEngine.Api/JobEngine.Api.csproj
```

### Run Worker

```bash
dotnet run --project workers/JobWorker/JobWorker.csproj
```

### Run Dashboard

```bash
cd dashboard/angular-dashboard
npm install
ng serve
```

Then open http://localhost:4200

## License

MIT
