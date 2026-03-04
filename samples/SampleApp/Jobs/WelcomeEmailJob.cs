using JobEngine;
using Microsoft.Extensions.Logging;

namespace SampleApp.Jobs;

public class WelcomeEmailJob : IJob
{
    private readonly ILogger<WelcomeEmailJob> _logger;

    public WelcomeEmailJob(ILogger<WelcomeEmailJob> logger) => _logger = logger;

    public Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("WelcomeEmailJob executed successfully");
        return Task.CompletedTask;
    }
}
