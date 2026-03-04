using JobEngine;
using Microsoft.Extensions.Logging;

namespace JobWorker.Jobs;

public class SendEmailJob : IJob
{
    private readonly ILogger<SendEmailJob> _logger;

    public SendEmailJob(ILogger<SendEmailJob> logger) => _logger = logger;

    public Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SendEmailJob executed");
        return Task.CompletedTask;
    }
}

public class ProcessOrderJob : IJob
{
    private readonly ILogger<ProcessOrderJob> _logger;

    public ProcessOrderJob(ILogger<ProcessOrderJob> logger) => _logger = logger;

    public Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ProcessOrderJob executed");
        return Task.CompletedTask;
    }
}

public class CleanupJob : IJob
{
    private readonly ILogger<CleanupJob> _logger;

    public CleanupJob(ILogger<CleanupJob> logger) => _logger = logger;

    public Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("CleanupJob executed");
        return Task.CompletedTask;
    }
}
