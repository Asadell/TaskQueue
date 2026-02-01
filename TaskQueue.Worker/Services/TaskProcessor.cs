namespace TaskQueue.Worker.Services;

using System.Diagnostics;
using TaskQueue.Worker.Models;

public class TaskProcessor
{
    private readonly string _workerId;
    private int _processedCount = 0;

    public TaskProcessor(string workerId)
    {
        _workerId = workerId;
    }

    public void ProcessTask(TaskMessage task)
    {
        _processedCount++;
        
        Console.WriteLine($"\\n{'=',-60}");
        Console.WriteLine($"🔄 [{_workerId}] Processing task #{_processedCount}");
        Console.WriteLine($"   Task ID: {task.TaskId}");
        Console.WriteLine($"   Type: {task.TaskType}");
        Console.WriteLine($"   Description: {task.Description}");
        Console.WriteLine($"   Processing time: {task.ProcessingTimeSeconds}s");
        
        if (task.Metadata.Any())
        {
            Console.WriteLine("   Metadata:");
            foreach (var meta in task.Metadata)
            {
                Console.WriteLine($"     - {meta.Key}: {meta.Value}");
            }
        }

        // Simulate processing dengan progress indicator
        var sw = Stopwatch.StartNew();
        int totalSeconds = task.ProcessingTimeSeconds;
        
        for (int i = 1; i <= totalSeconds; i++)
        {
            Thread.Sleep(1000);
            int percentage = (i * 100) / totalSeconds;
            Console.Write($"\\r   Progress: [{new string('█', percentage / 5)}{new string('░', 20 - percentage / 5)}] {percentage}%");
        }
        
        sw.Stop();
        Console.WriteLine($"\\n✅ [{_workerId}] Task completed in {sw.Elapsed.TotalSeconds:F2}s");
        Console.WriteLine($"   Total tasks processed by this worker: {_processedCount}");
        Console.WriteLine($"{'=',-60}\\n");
    }

    public void SimulateError(TaskMessage task)
    {
        Console.WriteLine($"\\n❌ [{_workerId}] ERROR processing task {task.TaskId}");
        Console.WriteLine($"   Description: {task.Description}");
        throw new Exception($"Simulated error for task {task.TaskId}");
    }
}