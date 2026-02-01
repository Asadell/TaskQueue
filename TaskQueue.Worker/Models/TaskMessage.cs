namespace TaskQueue.Worker.Models;

public class TaskMessage
{
    public string TaskId { get; set; } = string.Empty;
    public string TaskType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ProcessingTimeSeconds { get; set; }
    public DateTime CreatedAt { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
}