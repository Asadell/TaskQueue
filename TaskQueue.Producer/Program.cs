using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using TaskQueue.Producer.Models;

Console.WriteLine("=== RabbitMQ Task Queue Producer ===");
Console.WriteLine("Starting producer...\\n");

var factory = new ConnectionFactory
{
    HostName = "localhost",
    Port = 5672,
    UserName = "admin",
    Password = "admin123"
};

try
{
    using var connection = factory.CreateConnection();
    using var channel = connection.CreateModel();

    // Deklarasi durable queue
    string queueName = "task_queue";
    channel.QueueDeclare(
        queue: queueName,
        durable: true,        // Queue persistent (survive restart)
        exclusive: false,
        autoDelete: false,
        arguments: null
    );

    Console.WriteLine($"✅ Durable queue '{queueName}' berhasil dideklarasi");
    Console.WriteLine("\\nMenu:");
    Console.WriteLine("1. Generate single task");
    Console.WriteLine("2. Generate multiple tasks (bulk)");
    Console.WriteLine("3. Exit");

    var random = new Random();

    while (true)
    {
        Console.Write("\\nPilih menu (1-3): ");
        string? choice = Console.ReadLine();

        switch (choice)
        {
            case "1":
                SendSingleTask(channel, queueName, random);
                break;

            case "2":
                Console.Write("Jumlah task yang akan digenerate: ");
                if (int.TryParse(Console.ReadLine(), out int count) && count > 0)
                {
                    SendBulkTasks(channel, queueName, random, count);
                }
                else
                {
                    Console.WriteLine("❌ Input tidak valid!");
                }
                break;

            case "3":
                Console.WriteLine("\\n👋 Keluar dari producer...");
                return;

            default:
                Console.WriteLine("❌ Pilihan tidak valid!");
                break;
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"\\n❌ Error: {ex.Message}");
    Console.WriteLine("\\n💡 Pastikan RabbitMQ sudah running!");
    Console.WriteLine("   Jalankan: docker-compose up -d");
}

static void SendSingleTask(IModel channel, string queueName, Random random)
{
    var task = GenerateRandomTask(random);
    SendTask(channel, queueName, task);
    Console.WriteLine($"✅ Task dikirim: {task.TaskType} - {task.Description}");
}

static void SendBulkTasks(IModel channel, string queueName, Random random, int count)
{
    Console.WriteLine($"\\n📤 Mengirim {count} tasks...");
    
    for (int i = 0; i < count; i++)
    {
        var task = GenerateRandomTask(random);
        SendTask(channel, queueName, task);
        Console.WriteLine($"  [{i + 1}/{count}] ✅ {task.TaskType} - {task.Description}");
        
        // Small delay to avoid overwhelming
        Thread.Sleep(50);
    }
    
    Console.WriteLine($"\\n🎉 {count} tasks berhasil dikirim!");
}

static void SendTask(IModel channel, string queueName, TaskMessage task)
{
    // Serialize task to JSON
    string json = JsonSerializer.Serialize(task, new JsonSerializerOptions 
    { 
        WriteIndented = false 
    });
    
    byte[] body = Encoding.UTF8.GetBytes(json);

    // Set message properties untuk persistent message
    var properties = channel.CreateBasicProperties();
    properties.Persistent = true; // Message persistent

    // Kirim message
    channel.BasicPublish(
        exchange: "",
        routingKey: queueName,
        basicProperties: properties,
        body: body
    );
}

static TaskMessage GenerateRandomTask(Random random)
{
    var taskTypes = Enum.GetValues<TaskType>();
    var selectedType = taskTypes[random.Next(taskTypes.Length)];

    var task = new TaskMessage
    {
        TaskType = selectedType.ToString()
    };

    switch (selectedType)
    {
        case TaskType.EmailTask:
            task.Description = $"Send email to customer #{random.Next(1000, 9999)}";
            task.ProcessingTimeSeconds = random.Next(2, 5);
            task.Metadata["recipient"] = $"customer{random.Next(1000, 9999)}@example.com";
            task.Metadata["subject"] = "Important notification";
            break;

        case TaskType.ImageProcessTask:
            task.Description = $"Process image IMG_{random.Next(10000, 99999)}.jpg";
            task.ProcessingTimeSeconds = random.Next(5, 10);
            task.Metadata["imageSize"] = $"{random.Next(500, 5000)}KB";
            task.Metadata["operation"] = random.Next(2) == 0 ? "resize" : "compress";
            break;

        case TaskType.ReportTask:
            task.Description = $"Generate sales report for Q{random.Next(1, 5)}";
            task.ProcessingTimeSeconds = random.Next(8, 15);
            task.Metadata["quarter"] = $"Q{random.Next(1, 5)}";
            task.Metadata["year"] = "2024";
            break;

        case TaskType.DataSyncTask:
            task.Description = $"Sync data batch #{random.Next(100, 999)}";
            task.ProcessingTimeSeconds = random.Next(3, 8);
            task.Metadata["records"] = random.Next(1000, 10000).ToString();
            task.Metadata["source"] = "Database-A";
            break;

        case TaskType.BackupTask:
            task.Description = $"Backup database DB_{random.Next(1, 10)}";
            task.ProcessingTimeSeconds = random.Next(10, 20);
            task.Metadata["databaseName"] = $"DB_{random.Next(1, 10)}";
            task.Metadata["backupSize"] = $"{random.Next(100, 1000)}MB";
            break;
    }

    return task;
}