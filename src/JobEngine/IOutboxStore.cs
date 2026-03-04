namespace JobEngine;

/// <summary>
/// Transactional outbox for reliable event publishing.
/// </summary>
public interface IOutboxStore
{
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);
    Task AppendAsync(OutboxEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxEntry>> GetUnpublishedAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkPublishedAsync(string outboxId, CancellationToken cancellationToken = default);
}

public record OutboxEntry(
    string OutboxId,
    string EventType,
    string Payload,
    DateTime CreatedAt
);
