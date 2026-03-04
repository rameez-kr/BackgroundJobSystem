namespace JobEngine.Models;

/// <summary>
/// Execution attempt with lease and fencing token for exactly-once.
/// </summary>
public record JobAttempt(
    string AttemptId,
    string JobId,
    int AttemptNo,
    JobAttemptStatus Status,
    long? LeaseToken,
    DateTime? LeaseExpiry,
    string? WorkerId,
    DateTime? StartedAt,
    DateTime? FinishedAt,
    string? ErrorCode,
    string? ErrorMessage,
    string? OutputRef,
    string? TenantId
);

public enum JobAttemptStatus
{
    Enqueued,
    Running,
    Succeeded,
    Failed,
    DeadLetter,
    Cancelled
}
