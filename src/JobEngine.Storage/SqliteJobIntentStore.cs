using JobEngine.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobEngine.Storage;

public class SqliteJobIntentStore : IJobIntentStore
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteJobIntentStore> _logger;

    public SqliteJobIntentStore(IOptions<JobStoreOptions> options, ILogger<SqliteJobIntentStore> logger)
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
            CREATE TABLE IF NOT EXISTS job_intent (
                job_id TEXT PRIMARY KEY,
                tenant_id TEXT,
                name TEXT NOT NULL,
                handler_type TEXT NOT NULL,
                payload_ref TEXT NOT NULL,
                idempotency_key TEXT,
                priority INTEGER NOT NULL DEFAULT 0,
                queue TEXT NOT NULL DEFAULT 'default',
                created_at TEXT NOT NULL,
                schedule_time TEXT,
                status INTEGER NOT NULL,
                version INTEGER NOT NULL DEFAULT 1
            );
            CREATE INDEX IF NOT EXISTS IX_job_intent_tenant_status_schedule ON job_intent(tenant_id, status, schedule_time);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_job_intent_dedupe ON job_intent(tenant_id, idempotency_key) WHERE idempotency_key IS NOT NULL;

            CREATE TABLE IF NOT EXISTS job_attempt (
                attempt_id TEXT PRIMARY KEY,
                job_id TEXT NOT NULL,
                attempt_no INTEGER NOT NULL,
                status INTEGER NOT NULL,
                lease_token INTEGER,
                lease_expiry TEXT,
                worker_id TEXT,
                started_at TEXT,
                finished_at TEXT,
                error_code TEXT,
                error_message TEXT,
                output_ref TEXT,
                tenant_id TEXT,
                FOREIGN KEY (job_id) REFERENCES job_intent(job_id)
            );
            CREATE INDEX IF NOT EXISTS IX_job_attempt_job ON job_attempt(job_id, attempt_no);
            CREATE INDEX IF NOT EXISTS IX_job_attempt_status_lease ON job_attempt(status, lease_expiry);

            CREATE TABLE IF NOT EXISTS dedupe_key (
                tenant_id TEXT NOT NULL,
                idempotency_key TEXT NOT NULL,
                job_id TEXT NOT NULL,
                created_at TEXT NOT NULL,
                PRIMARY KEY (tenant_id, idempotency_key)
            );
            """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<JobIntent?> GetIntentAsync(string jobId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT job_id, tenant_id, name, handler_type, payload_ref, idempotency_key, priority, queue, created_at, schedule_time, status, version FROM job_intent WHERE job_id = @id";
        cmd.Parameters.AddWithValue("@id", jobId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await ReadIntentAsync(reader, cancellationToken);
    }

    public async Task<JobAttempt?> GetAttemptAsync(string attemptId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT attempt_id, job_id, attempt_no, status, lease_token, lease_expiry, worker_id, started_at, finished_at, error_code, error_message, output_ref, tenant_id FROM job_attempt WHERE attempt_id = @id";
        cmd.Parameters.AddWithValue("@id", attemptId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await ReadAttemptAsync(reader, cancellationToken);
    }

    public async Task<IReadOnlyList<JobAttempt>> GetAttemptsForJobAsync(string jobId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT attempt_id, job_id, attempt_no, status, lease_token, lease_expiry, worker_id, started_at, finished_at, error_code, error_message, output_ref, tenant_id FROM job_attempt WHERE job_id = @jobId ORDER BY attempt_no";
        cmd.Parameters.AddWithValue("@jobId", jobId);
        var list = new List<JobAttempt>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var a = ReadAttemptFromReader(reader);
            if (a != null) list.Add(a);
        }
        return list;
    }

    public async Task CreateIntentAsync(JobIntent intent, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO job_intent (job_id, tenant_id, name, handler_type, payload_ref, idempotency_key, priority, queue, created_at, schedule_time, status, version)
            VALUES (@jobId, @tenantId, @name, @handlerType, @payloadRef, @idempotencyKey, @priority, @queue, @createdAt, @scheduleTime, @status, @version)
            """;
        AddIntentParams(cmd, intent);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CreateAttemptAsync(JobAttempt attempt, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO job_attempt (attempt_id, job_id, attempt_no, status, lease_token, lease_expiry, worker_id, started_at, finished_at, error_code, error_message, output_ref, tenant_id)
            VALUES (@attemptId, @jobId, @attemptNo, @status, @leaseToken, @leaseExpiry, @workerId, @startedAt, @finishedAt, @errorCode, @errorMessage, @outputRef, @tenantId)
            """;
        AddAttemptParams(cmd, attempt);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAttemptAsync(JobAttempt attempt, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE job_attempt SET status=@status, lease_token=@leaseToken, lease_expiry=@leaseExpiry, worker_id=@workerId,
            started_at=@startedAt, finished_at=@finishedAt, error_code=@errorCode, error_message=@errorMessage, output_ref=@outputRef
            WHERE attempt_id=@attemptId
            """;
        AddAttemptParams(cmd, attempt);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> DedupeExistsAsync(string tenantId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM dedupe_key WHERE tenant_id = @tenantId AND idempotency_key = @key LIMIT 1";
        cmd.Parameters.AddWithValue("@tenantId", tenantId);
        cmd.Parameters.AddWithValue("@key", idempotencyKey);
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result != null;
    }

    public async Task<string?> GetJobIdByDedupeKeyAsync(string tenantId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT job_id FROM dedupe_key WHERE tenant_id = @tenantId AND idempotency_key = @key LIMIT 1";
        cmd.Parameters.AddWithValue("@tenantId", tenantId);
        cmd.Parameters.AddWithValue("@key", idempotencyKey);
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result?.ToString();
    }

    public async Task RecordDedupeAsync(string tenantId, string idempotencyKey, string jobId, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO dedupe_key (tenant_id, idempotency_key, job_id, created_at) VALUES (@tenantId, @key, @jobId, @created)";
        cmd.Parameters.AddWithValue("@tenantId", tenantId);
        cmd.Parameters.AddWithValue("@key", idempotencyKey);
        cmd.Parameters.AddWithValue("@jobId", jobId);
        cmd.Parameters.AddWithValue("@created", DateTime.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JobIntent>> GetEligibleIntentsAsync(string? tenantId, int limit, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow.ToString("O");
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT job_id, tenant_id, name, handler_type, payload_ref, idempotency_key, priority, queue, created_at, schedule_time, status, version
            FROM job_intent
            WHERE status IN (0, 1) AND (schedule_time IS NULL OR schedule_time <= @now)
            AND (@tenantId IS NULL OR tenant_id = @tenantId)
            ORDER BY priority DESC, created_at ASC
            LIMIT @limit
            """;
        cmd.Parameters.AddWithValue("@now", now);
        cmd.Parameters.AddWithValue("@tenantId", tenantId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@limit", limit);

        var list = new List<JobIntent>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var i = ReadIntentFromReader(reader);
            if (i != null) list.Add(i);
        }
        return list;
    }

    public async Task UpdateIntentStatusAsync(string jobId, JobIntentStatus status, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE job_intent SET status = @status WHERE job_id = @jobId";
        cmd.Parameters.AddWithValue("@status", (int)status);
        cmd.Parameters.AddWithValue("@jobId", jobId);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddIntentParams(SqliteCommand cmd, JobIntent intent)
    {
        cmd.Parameters.AddWithValue("@jobId", intent.JobId);
        cmd.Parameters.AddWithValue("@tenantId", intent.TenantId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@name", intent.Name);
        cmd.Parameters.AddWithValue("@handlerType", intent.HandlerType);
        cmd.Parameters.AddWithValue("@payloadRef", intent.PayloadRef);
        cmd.Parameters.AddWithValue("@idempotencyKey", intent.IdempotencyKey ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@priority", intent.Priority);
        cmd.Parameters.AddWithValue("@queue", intent.Queue);
        cmd.Parameters.AddWithValue("@createdAt", intent.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@scheduleTime", intent.ScheduleTime?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@status", (int)intent.Status);
        cmd.Parameters.AddWithValue("@version", intent.Version);
    }

    private static void AddAttemptParams(SqliteCommand cmd, JobAttempt attempt)
    {
        cmd.Parameters.AddWithValue("@attemptId", attempt.AttemptId);
        cmd.Parameters.AddWithValue("@jobId", attempt.JobId);
        cmd.Parameters.AddWithValue("@attemptNo", attempt.AttemptNo);
        cmd.Parameters.AddWithValue("@status", (int)attempt.Status);
        cmd.Parameters.AddWithValue("@leaseToken", attempt.LeaseToken ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@leaseExpiry", attempt.LeaseExpiry?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@workerId", attempt.WorkerId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@startedAt", attempt.StartedAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@finishedAt", attempt.FinishedAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@errorCode", attempt.ErrorCode ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@errorMessage", attempt.ErrorMessage ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@outputRef", attempt.OutputRef ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@tenantId", attempt.TenantId ?? (object)DBNull.Value);
    }

    private static async Task<JobIntent?> ReadIntentAsync(SqliteDataReader reader, CancellationToken ct)
    {
        if (!await reader.ReadAsync(ct)) return null;
        return ReadIntentFromReader(reader);
    }

    private static JobIntent? ReadIntentFromReader(SqliteDataReader reader)
    {
        if (reader.IsDBNull(0)) return null;
        return new JobIntent(
            reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5),
            reader.GetInt32(6),
            reader.GetString(7),
            DateTime.Parse(reader.GetString(8)),
            reader.IsDBNull(9) ? null : DateTime.Parse(reader.GetString(9)),
            (JobIntentStatus)reader.GetInt32(10),
            reader.GetInt32(11)
        );
    }

    private static async Task<JobAttempt?> ReadAttemptAsync(SqliteDataReader reader, CancellationToken ct)
    {
        if (!await reader.ReadAsync(ct)) return null;
        return ReadAttemptFromReader(reader);
    }

    private static JobAttempt? ReadAttemptFromReader(SqliteDataReader reader)
    {
        if (reader.IsDBNull(0)) return null;
        return new JobAttempt(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetInt32(2),
            (JobAttemptStatus)reader.GetInt32(3),
            reader.IsDBNull(4) ? null : reader.GetInt64(4),
            reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
            reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
            reader.IsDBNull(9) ? null : reader.GetString(9),
            reader.IsDBNull(10) ? null : reader.GetString(10),
            reader.IsDBNull(11) ? null : reader.GetString(11),
            reader.IsDBNull(12) ? null : reader.GetString(12)
        );
    }
}
