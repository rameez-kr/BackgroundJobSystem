using System.Collections.Concurrent;

namespace JobEngine;

public class InMemoryLeaseService : ILeaseService
{
    private readonly ConcurrentDictionary<string, LeaseEntry> _leases = new();
    private long _fencingToken;

    public Task<LeaseResult?> AcquireAsync(string attemptId, string workerId, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var token = Interlocked.Increment(ref _fencingToken);
        var expiry = DateTime.UtcNow.Add(duration);
        var entry = new LeaseEntry { FencingToken = token, WorkerId = workerId, Expiry = expiry };

        if (_leases.TryAdd(attemptId, entry) || (_leases.TryGetValue(attemptId, out var existing) && existing.Expiry < DateTime.UtcNow))
        {
            _leases[attemptId] = entry;
            return Task.FromResult<LeaseResult?>(new LeaseResult(token, expiry));
        }
        return Task.FromResult<LeaseResult?>(null);
    }

    public Task<bool> RenewAsync(string attemptId, long fencingToken, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        if (!_leases.TryGetValue(attemptId, out var entry) || entry.FencingToken != fencingToken)
            return Task.FromResult(false);

        entry.Expiry = DateTime.UtcNow.Add(duration);
        return Task.FromResult(true);
    }

    public Task ReleaseAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default)
    {
        if (_leases.TryGetValue(attemptId, out var entry) && entry.FencingToken == fencingToken)
            _leases.TryRemove(attemptId, out _);
        return Task.CompletedTask;
    }

    public Task<bool> ValidateAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default)
    {
        if (!_leases.TryGetValue(attemptId, out var entry))
            return Task.FromResult(false);
        return Task.FromResult(entry.FencingToken == fencingToken && entry.Expiry > DateTime.UtcNow);
    }

    private class LeaseEntry
    {
        public long FencingToken { get; set; }
        public string? WorkerId { get; set; }
        public DateTime Expiry { get; set; }
    }
}
