namespace JobEngine;

/// <summary>
/// Lease and lock service for exactly-once execution. Uses fencing tokens.
/// </summary>
public interface ILeaseService
{
    /// <summary>
    /// Acquire a lease for the attempt. Returns fencing token (monotonically increasing).
    /// </summary>
    Task<LeaseResult?> AcquireAsync(string attemptId, string workerId, TimeSpan duration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renew lease. Only succeeds if current fencing token matches.
    /// </summary>
    Task<bool> RenewAsync(string attemptId, long fencingToken, TimeSpan duration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Release lease.
    /// </summary>
    Task ReleaseAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if lease is valid (not expired, token matches).
    /// </summary>
    Task<bool> ValidateAsync(string attemptId, long fencingToken, CancellationToken cancellationToken = default);
}

public record LeaseResult(long FencingToken, DateTime Expiry);
