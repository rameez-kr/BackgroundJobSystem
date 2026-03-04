using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace JobEngine.Storage;

public class SqliteOutboxStore : IOutboxStore
{
    private readonly string _connectionString;

    public SqliteOutboxStore(IOptions<JobStoreOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Outbox (
                OutboxId TEXT PRIMARY KEY,
                EventType TEXT NOT NULL,
                Payload TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                PublishedAt TEXT
            );
            CREATE INDEX IF NOT EXISTS IX_Outbox_Unpublished ON Outbox(PublishedAt) WHERE PublishedAt IS NULL;
            """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task AppendAsync(OutboxEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Outbox (OutboxId, EventType, Payload, CreatedAt) VALUES (@id, @type, @payload, @created)";
        cmd.Parameters.AddWithValue("@id", entry.OutboxId);
        cmd.Parameters.AddWithValue("@type", entry.EventType);
        cmd.Parameters.AddWithValue("@payload", entry.Payload);
        cmd.Parameters.AddWithValue("@created", entry.CreatedAt.ToString("O"));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxEntry>> GetUnpublishedAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT OutboxId, EventType, Payload, CreatedAt FROM Outbox WHERE PublishedAt IS NULL ORDER BY CreatedAt LIMIT @limit";
        cmd.Parameters.AddWithValue("@limit", batchSize);

        var list = new List<OutboxEntry>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new OutboxEntry(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                DateTime.Parse(reader.GetString(3))
            ));
        }
        return list;
    }

    public async Task MarkPublishedAsync(string outboxId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Outbox SET PublishedAt = @now WHERE OutboxId = @id";
        cmd.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@id", outboxId);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
