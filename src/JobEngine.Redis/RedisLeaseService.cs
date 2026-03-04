using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace JobEngine.Redis;

public class RedisLeaseService : ILeaseService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RedisQueueOptions _options;
    private readonly ILogger<RedisLeaseService> _logger;
    private const string LeasePrefix = "lease:";
    private const string TokenKey = "lease:fencing_token";

    public RedisLeaseService(IConnectionMultiplexer redis, Microsoft.Extensions.Options.IOptions<RedisQueueOptions> options, ILogger<RedisLeaseService> logger)
    {
        _redis = redis;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<LeaseResult?> AcquireAsync(string attemptId, string workerId, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var key = LeasePrefix + attemptId;
        var token = await db.StringIncrementAsync(TokenKey);

        var lease = new LeaseData { FencingToken = token, WorkerId = workerId, Expiry = DateTime.UtcNow.Add(duration) };
        var json = JsonSerializer.Serialize(lease);
        var acquired = await db.StringSetAsync(key, json, duration, when: When.NotExists);

        if (!acquired)
        {
            var existing = await db.StringGetAsync(key);
            if (!existing.IsNullOrEmpty)
            {
                var existingLease = JsonSerializer.Deserialize<LeaseData>(existing!);
                if (existingLease != null && existingLease.Expiry > DateTime.UtcNow)
                    return null;
            }
            await db.StringSetAsync(key, json, duration);
        }

        return new LeaseResult(token, lease.Expiry);
    }

    public async Task<bool> RenewAsync(string attemptId, long fencingToken, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var key = LeasePrefix + attemptId;
        var existing = await db.StringGetAsync(key);
        if (existing.IsNullOrEmpty) return false;

        var lease = JsonSerializer.Deserialize<LeaseData>(existing!);
        if (lease == null || lease.FencingToken != fencingToken) return false;

        lease.Expiry = DateTime.UtcNow.Add(duration);
        await db.StringSetAsync(key, JsonSerializer.Serialize(lease), duration);
        return true;
    }

    public async Task ReleaseAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var key = LeasePrefix + attemptId;
        var existing = await db.StringGetAsync(key);
        if (existing.IsNullOrEmpty) return;

        var lease = JsonSerializer.Deserialize<LeaseData>(existing!);
        if (lease != null && lease.FencingToken == fencingToken)
            await db.KeyDeleteAsync(key);
    }

    public async Task<bool> ValidateAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var key = LeasePrefix + attemptId;
        var existing = await db.StringGetAsync(key);
        if (existing.IsNullOrEmpty) return false;

        var lease = JsonSerializer.Deserialize<LeaseData>(existing!);
        return lease != null && lease.FencingToken == fencingToken && lease.Expiry > DateTime.UtcNow;
    }

    private class LeaseData
    {
        public long FencingToken { get; set; }
        public string? WorkerId { get; set; }
        public DateTime Expiry { get; set; }
    }
}
