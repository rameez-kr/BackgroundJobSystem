namespace JobEngine.Models;

public record JobMessage(
    string Id,
    string JobType,
    string Payload,
    int RetryCount = 0,
    DateTime? ScheduledAt = null,
    string? AttemptId = null,
    string? TenantId = null
);
