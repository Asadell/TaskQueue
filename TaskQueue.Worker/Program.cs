using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using TaskQueue.Worker.Models;
using TaskQueue.Worker.Services;

// Generate unique worker ID
string workerId = $"Worker-{Guid.NewGuid().ToString()[..8]}";

Console.WriteLine("=== RabbitMQ Task Queue Worker ===");
Console.WriteLine($"Worker ID: {workerId}");
Console.WriteLine("Starting worker...\\n");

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

    // Deklarasi durable queue (harus sama dengan producer)
    string queueName = "task_queue";
    channel.QueueDeclare(
        queue: queueName,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null
    );

    // Set prefetch count = 1 untuk fair dispatch
    // Worker hanya ambil 1 message at a time
    channel.BasicQos(
        prefetchSize: 0,
        prefetchCount: 1,  // Fair dispatch: 1 message per worker
        global: false
    );

    Console.WriteLine($"✅ Connected to queue '{queueName}'");
    Console.WriteLine($"⚙️  Prefetch count: 1 (fair dispatch enabled)");
    Console.WriteLine($"📨 Waiting for tasks... (Press Ctrl+C to exit)\\n");

    var processor = new TaskProcessor(workerId);
    var consumer = new EventingBasicConsumer(channel);

    consumer.Received += (model, ea) =>
    {
        byte[] body = ea.Body.ToArray();
        string json = Encoding.UTF8.GetString(body);
        
        TaskMessage? task = null;
        
        try
        {
            // Deserialize task
            task = JsonSerializer.Deserialize<TaskMessage>(json);
            
            if (task == null)
            {
                throw new Exception("Failed to deserialize task");
            }

            // Process task
            processor.ProcessTask(task);

            // Manual ACK setelah task berhasil diproses
            channel.BasicAck(
                deliveryTag: ea.DeliveryTag,
                multiple: false
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\\n❌ [{workerId}] Error processing task: {ex.Message}");
            
            // NACK message jika error
            // requeue=true: kembalikan ke queue untuk di-retry
            // requeue=false: buang message (atau ke dead letter queue jika ada)
            channel.BasicNack(
                deliveryTag: ea.DeliveryTag,
                multiple: false,
                requeue: true  // Re-queue untuk retry
            );
            
            Console.WriteLine($"   Message di-requeue untuk retry\\n");
        }
    };

    // Consume dengan manual acknowledgment
    channel.BasicConsume(
        queue: queueName,
        autoAck: false,  // MANUAL ACK (penting!)
        consumer: consumer
    );

    Console.WriteLine("✅ Worker is running!");
    Console.WriteLine("💡 Tip: Jalankan multiple workers untuk melihat load balancing\\n");
    
    // Keep worker running
    Console.WriteLine("Press [Enter] to stop worker...");
    Console.ReadLine();
}
catch (Exception ex)
{
    Console.WriteLine($"\\n❌ Error: {ex.Message}");
    Console.WriteLine("\\n💡 Pastikan RabbitMQ sudah running!");
    Console.WriteLine("   Jalankan: docker-compose up -d");
}

Console.WriteLine($"\\n👋 Worker {workerId} stopped.");