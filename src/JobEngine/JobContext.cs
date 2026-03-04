namespace JobEngine;

public class JobContext : IJobContext
{
    public string Payload { get; set; } = "{}";
}
