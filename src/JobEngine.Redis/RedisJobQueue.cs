using System.Text.Json;
using JobEngine.Models;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace JobEngine.Redis;

public class RedisJobQueue : IJobQueue
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RedisQueueOptions _options;
    private readonly ILogger<RedisJobQueue> _logger;

    public RedisJobQueue(IConnectionMultiplexer redis, Microsoft.Extensions.Options.IOptions<RedisQueueOptions> options, ILogger<RedisJobQueue> logger)
    {
        _redis = redis;
        _options = options.Value;
        _logger = logger;
    }

    public async Task EnqueueAsync(JobMessage message, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var json = JsonSerializer.Serialize(message);
        await db.ListLeftPushAsync(_options.QueueKey, json);
        _logger.LogDebug("Enqueued job {JobId} ({JobType})", message.Id, message.JobType);
    }

    public async Task<JobMessage?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var json = await db.ListRightPopAsync(_options.QueueKey);
        if (json.IsNullOrEmpty) return null;

        try
        {
            return JsonSerializer.Deserialize<JobMessage>(json!);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize job message: {Json}", json);
            return null;
        }
    }

    public async Task<long> GetQueueLengthAsync(CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        return await db.ListLengthAsync(_options.QueueKey);
    }
}

public class RedisQueueOptions
{
    public string ConnectionString { get; set; } = "localhost";
    public string QueueKey { get; set; } = "backgroundjobs:queue";
}
