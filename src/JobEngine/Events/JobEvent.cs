namespace JobEngine.Events;

/// <summary>
/// Immutable event emitted on every job state transition.
/// </summary>
public abstract record JobEvent(
    string EventId,
    string EventType,
    string JobId,
    string? AttemptId,
    string? TenantId,
    DateTime Timestamp,
    IReadOnlyDictionary<string, string>? Metadata = null
);

public record JobCreatedEvent(
    string EventId,
    string JobId,
    string? TenantId,
    DateTime Timestamp,
    string HandlerType,
    string? IdempotencyKey,
    int Priority,
    string Queue
) : JobEvent(EventId, "JobCreated", JobId, null, TenantId, Timestamp);

public record JobScheduledEvent(
    string EventId,
    string JobId,
    string? TenantId,
    DateTime Timestamp,
    DateTime ScheduleTime
) : JobEvent(EventId, "JobScheduled", JobId, null, TenantId, Timestamp);

public record JobEnqueuedEvent(
    string EventId,
    string JobId,
    string AttemptId,
    string? TenantId,
    DateTime Timestamp
) : JobEvent(EventId, "JobEnqueued", JobId, AttemptId, TenantId, Timestamp);

public record JobDispatchedEvent(
    string EventId,
    string JobId,
    string AttemptId,
    string? TenantId,
    DateTime Timestamp,
    string WorkerId
) : JobEvent(EventId, "JobDispatched", JobId, AttemptId, TenantId, Timestamp);

public record JobRunningEvent(
    string EventId,
    string JobId,
    string AttemptId,
    string? TenantId,
    DateTime Timestamp,
    long LeaseToken
) : JobEvent(EventId, "JobRunning", JobId, AttemptId, TenantId, Timestamp);

public record JobSucceededEvent(
    string EventId,
    string JobId,
    string AttemptId,
    string? TenantId,
    DateTime Timestamp,
    double DurationSeconds,
    string? OutputRef
) : JobEvent(EventId, "JobSucceeded", JobId, AttemptId, TenantId, Timestamp);

public record JobFailedEvent(
    string EventId,
    string JobId,
    string AttemptId,
    string? TenantId,
    DateTime Timestamp,
    string ErrorCode,
    string? ErrorMessage
) : JobEvent(EventId, "JobFailed", JobId, AttemptId, TenantId, Timestamp);

public record JobCancelledEvent(
    string EventId,
    string JobId,
    string? AttemptId,
    string? TenantId,
    DateTime Timestamp,
    string? Reason
) : JobEvent(EventId, "JobCancelled", JobId, AttemptId, TenantId, Timestamp);
