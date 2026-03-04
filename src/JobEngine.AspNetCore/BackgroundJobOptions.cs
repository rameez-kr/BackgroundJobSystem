namespace JobEngine.AspNetCore;

/// <summary>
/// Configuration for the background job system.
/// </summary>
public class BackgroundJobOptions
{
    /// <summary>
    /// Path for the dashboard (e.g. "/jobs"). Default: "/jobs"
    /// </summary>
    public string DashboardPath { get; set; } = "/jobs";

    /// <summary>
    /// SQLite connection string for job storage. Default: "Data Source=jobs.db"
    /// </summary>
    public string ConnectionString { get; set; } = "Data Source=jobs.db";

    /// <summary>
    /// Redis connection string. If empty, uses in-memory queue (single process).
    /// Set to "localhost" or your Redis URL for distributed workers.
    /// </summary>
    public string RedisConnectionString { get; set; } = "";

    /// <summary>
    /// Redis queue key. Default: "backgroundjobs:queue"
    /// </summary>
    public string RedisQueueKey { get; set; } = "backgroundjobs:queue";

    /// <summary>
    /// Run the worker in-process when using in-memory queue. Default: true
    /// </summary>
    public bool RunWorkerInProcess { get; set; } = true;

    /// <summary>
    /// Use event-driven architecture: JobIntent, outbox, dispatcher, exactly-once.
    /// When true, jobs go through JobIntent -> Outbox -> Dispatcher -> Queue.
    /// </summary>
    public bool UseEventDriven { get; set; } = false;

    /// <summary>
    /// Default tenant ID when not specified. Used for multi-tenant isolation.
    /// </summary>
    public string DefaultTenantId { get; set; } = "default";
}
