using JobEngine.Models;

namespace JobEngine;

/// <summary>
/// State store for job intents (immutable) and attempts.
/// Source of truth - broker carries work, DB is truth.
/// </summary>
public interface IJobIntentStore
{
    Task<JobIntent?> GetIntentAsync(string jobId, CancellationToken cancellationToken = default);
    Task<JobAttempt?> GetAttemptAsync(string attemptId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobAttempt>> GetAttemptsForJobAsync(string jobId, CancellationToken cancellationToken = default);
    Task CreateIntentAsync(JobIntent intent, CancellationToken cancellationToken = default);
    Task CreateAttemptAsync(JobAttempt attempt, CancellationToken cancellationToken = default);
    Task UpdateAttemptAsync(JobAttempt attempt, CancellationToken cancellationToken = default);
    Task<bool> DedupeExistsAsync(string tenantId, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<string?> GetJobIdByDedupeKeyAsync(string tenantId, string idempotencyKey, CancellationToken cancellationToken = default);
    Task RecordDedupeAsync(string tenantId, string idempotencyKey, string jobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobIntent>> GetEligibleIntentsAsync(string? tenantId, int limit, CancellationToken cancellationToken = default);
    Task UpdateIntentStatusAsync(string jobId, JobIntentStatus status, CancellationToken cancellationToken = default);
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);
}
