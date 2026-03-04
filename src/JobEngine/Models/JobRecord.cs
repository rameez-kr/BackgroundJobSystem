namespace JobEngine.Models;

public class JobRecord
{
    public string Id { get; set; } = string.Empty;
    public string JobType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public JobStatus Status { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public double? DurationSeconds { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
}

public enum JobStatus
{
    Queued,
    Processing,
    Completed,
    Failed,
}
