namespace TaskQueue.Producer.Models;

public class TaskMessage
{
    public string TaskId { get; set; } = Guid.NewGuid().ToString();
    public string TaskType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ProcessingTimeSeconds { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public enum TaskType
{
    EmailTask,
    ImageProcessTask,
    ReportTask,
    DataSyncTask,
    BackupTask
}