using JobEngine.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobEngine.Storage;

public class SqliteScheduleStore : IScheduleStore
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteScheduleStore> _logger;

    public SqliteScheduleStore(IOptions<JobStoreOptions> options, ILogger<SqliteScheduleStore> logger)
    {
        _connectionString = options.Value.ConnectionString;
        _logger = logger;
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS schedules (
                schedule_id TEXT PRIMARY KEY,
                tenant_id TEXT,
                cron_expression TEXT NOT NULL,
                timezone TEXT,
                job_type TEXT NOT NULL,
                payload TEXT,
                misfire_policy INTEGER NOT NULL DEFAULT 1,
                next_fire_time TEXT NOT NULL,
                paused INTEGER NOT NULL DEFAULT 0,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_schedules_next_fire ON schedules(paused, next_fire_time) WHERE paused = 0;
            """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<string> UpsertAsync(ScheduleDefinition schedule, DateTime nextFire, CancellationToken cancellationToken = default)
    {
        var scheduleId = schedule.ScheduleId ?? Guid.NewGuid().ToString("N")[..12];
        var now = DateTime.UtcNow.ToString("O");

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO schedules (schedule_id, tenant_id, cron_expression, timezone, job_type, payload, misfire_policy, next_fire_time, paused, created_at, updated_at)
            VALUES (@id, @tenantId, @cron, @tz, @jobType, @payload, @misfire, @nextFire, 0, @now, @now)
            ON CONFLICT(schedule_id) DO UPDATE SET
                cron_expression = @cron,
                timezone = @tz,
                job_type = @jobType,
                payload = @payload,
                misfire_policy = @misfire,
                next_fire_time = @nextFire,
                updated_at = @now
            """;
        cmd.Parameters.AddWithValue("@id", scheduleId);
        cmd.Parameters.AddWithValue("@tenantId", schedule.TenantId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@cron", schedule.CronExpression);
        cmd.Parameters.AddWithValue("@tz", schedule.Timezone ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@jobType", schedule.JobType);
        cmd.Parameters.AddWithValue("@payload", schedule.Payload ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@misfire", (int)schedule.MisfirePolicy);
        cmd.Parameters.AddWithValue("@nextFire", nextFire.ToString("O"));
        cmd.Parameters.AddWithValue("@now", now);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return scheduleId;
    }

    public async Task<IReadOnlyList<ScheduleFire>> GetDueAsync(int limit, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow.ToString("O");
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT schedule_id, cron_expression, timezone, tenant_id, job_type, payload, next_fire_time
            FROM schedules
            WHERE paused = 0 AND next_fire_time <= @now
            ORDER BY next_fire_time
            LIMIT @limit
            """;
        cmd.Parameters.AddWithValue("@now", now);
        cmd.Parameters.AddWithValue("@limit", limit);

        var list = new List<ScheduleFire>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new ScheduleFire(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                DateTime.Parse(reader.GetString(6))
            ));
        }
        return list;
    }

    public async Task UpdateNextFireAsync(string scheduleId, DateTime nextFire, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE schedules SET next_fire_time = @next, updated_at = @now WHERE schedule_id = @id";
        cmd.Parameters.AddWithValue("@next", nextFire.ToString("O"));
        cmd.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@id", scheduleId);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
