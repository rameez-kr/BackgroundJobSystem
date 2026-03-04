using JobEngine.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobEngine.Storage;

public class SqliteJobStore : IJobStore
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteJobStore> _logger;

    public SqliteJobStore(IOptions<JobStoreOptions> options, ILogger<SqliteJobStore> logger)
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
            CREATE TABLE IF NOT EXISTS Jobs (
                Id TEXT PRIMARY KEY,
                JobType TEXT NOT NULL,
                Payload TEXT NOT NULL,
                Status INTEGER NOT NULL,
                RetryCount INTEGER NOT NULL DEFAULT 0,
                MaxRetries INTEGER NOT NULL DEFAULT 3,
                DurationSeconds REAL,
                ErrorMessage TEXT,
                CreatedAt TEXT NOT NULL,
                StartedAt TEXT,
                CompletedAt TEXT,
                ScheduledAt TEXT
            );
            CREATE INDEX IF NOT EXISTS IX_Jobs_Status ON Jobs(Status);
            CREATE INDEX IF NOT EXISTS IX_Jobs_CreatedAt ON Jobs(CreatedAt);
            """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<JobRecord?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Jobs WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await ReadJobAsync(reader, cancellationToken);
    }

    public async Task<IReadOnlyList<JobRecord>> GetJobsAsync(string? status = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        var sql = "SELECT * FROM Jobs";
        var parameters = new List<SqliteParameter>();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<JobStatus>(status, true, out var statusEnum))
        {
            sql += " WHERE Status = @status";
            parameters.Add(new SqliteParameter("@status", (int)statusEnum));
        }
        sql += " ORDER BY CreatedAt DESC LIMIT @limit OFFSET @offset";
        parameters.Add(new SqliteParameter("@limit", pageSize));
        parameters.Add(new SqliteParameter("@offset", (page - 1) * pageSize));

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(parameters.ToArray());

        var list = new List<JobRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var job = ReadJobFromReader(reader);
            if (job != null) list.Add(job);
        }
        return list;
    }

    public async Task<int> GetTotalCountAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        var sql = "SELECT COUNT(*) FROM Jobs";
        var parameters = new List<SqliteParameter>();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<JobStatus>(status, true, out var statusEnum))
        {
            sql += " WHERE Status = @status";
            parameters.Add(new SqliteParameter("@status", (int)statusEnum));
        }

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(parameters.ToArray());
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        var today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

        var queries = new[]
        {
            ("Queued", (int)JobStatus.Queued),
            ("Processing", (int)JobStatus.Processing),
            ("Completed", (int)JobStatus.Completed),
            ("Failed", (int)JobStatus.Failed),
        };

        var counts = new Dictionary<string, int>();
        foreach (var (name, status) in queries)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Jobs WHERE Status = @status";
            cmd.Parameters.AddWithValue("@status", status);
            counts[name] = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Jobs WHERE Status = 2 AND date(CompletedAt) = date('now')";
            counts["SucceededToday"] = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Jobs WHERE Status = 3 AND date(CompletedAt) = date('now')";
            counts["FailedToday"] = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        double avgDuration = 0;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT AVG(DurationSeconds) FROM Jobs WHERE Status = 2 AND DurationSeconds IS NOT NULL";
            var avg = await cmd.ExecuteScalarAsync(cancellationToken);
            if (avg != null && avg != DBNull.Value) avgDuration = Convert.ToDouble(avg);
        }

        return new DashboardStats(
            counts["Queued"],
            counts["Processing"],
            counts["Completed"],
            counts["Failed"],
            counts["SucceededToday"],
            counts["FailedToday"],
            avgDuration
        );
    }

    public async Task CreateAsync(JobRecord job, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Jobs (Id, JobType, Payload, Status, RetryCount, MaxRetries, DurationSeconds, ErrorMessage, CreatedAt, StartedAt, CompletedAt, ScheduledAt)
            VALUES (@id, @jobType, @payload, @status, @retryCount, @maxRetries, @durationSeconds, @errorMessage, @createdAt, @startedAt, @completedAt, @scheduledAt)
            """;
        AddParameters(cmd, job);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(JobRecord job, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Jobs SET JobType=@jobType, Payload=@payload, Status=@status, RetryCount=@retryCount, MaxRetries=@maxRetries,
            DurationSeconds=@durationSeconds, ErrorMessage=@errorMessage, CreatedAt=@createdAt, StartedAt=@startedAt, CompletedAt=@completedAt, ScheduledAt=@scheduledAt
            WHERE Id=@id
            """;
        AddParameters(cmd, job);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Jobs WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddParameters(SqliteCommand cmd, JobRecord job)
    {
        cmd.Parameters.AddWithValue("@id", job.Id);
        cmd.Parameters.AddWithValue("@jobType", job.JobType);
        cmd.Parameters.AddWithValue("@payload", job.Payload);
        cmd.Parameters.AddWithValue("@status", (int)job.Status);
        cmd.Parameters.AddWithValue("@retryCount", job.RetryCount);
        cmd.Parameters.AddWithValue("@maxRetries", job.MaxRetries);
        cmd.Parameters.AddWithValue("@durationSeconds", job.DurationSeconds.HasValue ? (object)job.DurationSeconds.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@errorMessage", job.ErrorMessage ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@createdAt", job.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@startedAt", job.StartedAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@completedAt", job.CompletedAt?.ToString("O") ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@scheduledAt", job.ScheduledAt?.ToString("O") ?? (object)DBNull.Value);
    }

    private static async Task<JobRecord?> ReadJobAsync(SqliteDataReader reader, CancellationToken ct)
    {
        if (!await reader.ReadAsync(ct)) return null;
        return ReadJobFromReader(reader);
    }

    private static JobRecord? ReadJobFromReader(SqliteDataReader reader)
    {
        if (reader.IsDBNull(0)) return null;
        return new JobRecord
        {
            Id = reader.GetString(0),
            JobType = reader.GetString(1),
            Payload = reader.GetString(2),
            Status = (JobStatus)reader.GetInt32(3),
            RetryCount = reader.GetInt32(4),
            MaxRetries = reader.GetInt32(5),
            DurationSeconds = reader.IsDBNull(6) ? null : reader.GetDouble(6),
            ErrorMessage = reader.IsDBNull(7) ? null : reader.GetString(7),
            CreatedAt = DateTime.Parse(reader.GetString(8)),
            StartedAt = reader.IsDBNull(9) ? null : DateTime.Parse(reader.GetString(9)),
            CompletedAt = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10)),
            ScheduledAt = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11)),
        };
    }
}

public class JobStoreOptions
{
    public string ConnectionString { get; set; } = "Data Source=jobs.db";
}
