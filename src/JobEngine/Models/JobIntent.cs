namespace JobEngine.Models;

/// <summary>
/// Immutable job intent - never overwritten. Changes create new versions or attempts.
/// </summary>
public record JobIntent(
    string JobId,
    string? TenantId,
    string Name,
    string HandlerType,
    string PayloadRef,
    string? IdempotencyKey,
    int Priority,
    string Queue,
    DateTime CreatedAt,
    DateTime? ScheduleTime,
    JobIntentStatus Status,
    int Version = 1
);

public enum JobIntentStatus
{
    Created,
    Scheduled,
    Enqueued,
    Cancelled
}
