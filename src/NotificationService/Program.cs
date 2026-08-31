using NotificationService.Configuration;
using NotificationService.Services;
using Shared.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLogging();

var rabbitMQConfig = builder.Configuration.GetSection("RabbitMQ").Get<RabbitMQConfig>() ?? new RabbitMQConfig();
var notificationSettings = builder.Configuration.GetSection("Notification").Get<NotificationSettings>() ?? new NotificationSettings();
builder.Services.AddSingleton(rabbitMQConfig);
builder.Services.AddSingleton(notificationSettings);
builder.Services.AddSingleton<IProcessedEventTracker, ProcessedEventTracker>();
builder.Services.AddScoped<IPaymentEventConsumer, PaymentEventConsumer>();

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogger<Program>>();

try
{
    logger.LogInformation("Notification Service starting...");
    var consumer = app.Services.GetRequiredService<IPaymentEventConsumer>();
    var cts = new CancellationTokenSource();

    var consumerTask = consumer.StartListeningAsync(cts.Token);

    Console.CancelKeyPress += (sender, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
        logger.LogInformation("Notification Service shutting down...");
    };

    await consumerTask;
}
catch (Exception ex)
{
    logger.LogError(ex, "Notification Service failed to start");
    Environment.Exit(1);
}
