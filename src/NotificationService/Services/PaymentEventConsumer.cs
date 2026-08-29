using System.Text;
using System.Text.Json;
using NotificationService.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Events;
using Shared.RabbitMQ;

namespace NotificationService.Services;

public interface IPaymentEventConsumer
{
    Task StartListeningAsync(CancellationToken cancellationToken);
}

public class PaymentEventConsumer : IPaymentEventConsumer
{
    private readonly RabbitMQConfig _config;
    private readonly NotificationSettings _settings;
    private readonly ILogger<PaymentEventConsumer> _logger;

    public PaymentEventConsumer(
        RabbitMQConfig config,
        NotificationSettings settings,
        ILogger<PaymentEventConsumer> logger)
    {
        _config = config;
        _settings = settings;
        _logger = logger;
    }

    public async Task StartListeningAsync(CancellationToken cancellationToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _config.Host,
                Port = _config.Port,
                UserName = _config.Username,
                Password = _config.Password,
                DispatchConsumersAsync = true
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.ExchangeDeclare(_config.PaymentEventExchange, ExchangeType.Direct, durable: true);
            channel.QueueDeclare(_config.PaymentEventQueue, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(_config.PaymentEventQueue, _config.PaymentEventExchange, _config.PaymentEventRoutingKey);

            _logger.LogInformation("RabbitMQ consumer started, waiting for messages...");

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var @event = JsonSerializer.Deserialize<PaymentProcessedEvent>(json);

                    if (@event != null)
                    {
                        await HandlePaymentEventAsync(@event);
                    }

                    channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing payment event");
                    channel.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            channel.BasicConsume(_config.PaymentEventQueue, autoAck: false, consumer: consumer);

            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(_settings.ConsumerPollingIntervalMs, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Notification Service shutting down...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RabbitMQ consumer error");
            throw;
        }
    }

    private async Task HandlePaymentEventAsync(PaymentProcessedEvent @event)
    {
        _logger.LogInformation(
            "Processing payment event - Token: {Token}, IsSuccess: {IsSuccess}",
            @event.Token,
            @event.IsSuccess);

        try
        {
            await SendCallbackAsync(@event);
            LogPaymentEvent(@event);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling payment event for token: {Token}", @event.Token);
        }
    }

    private async Task SendCallbackAsync(PaymentProcessedEvent @event)
    {
        if (string.IsNullOrEmpty(@event.RedirectUrl))
        {
            _logger.LogWarning("No redirect URL for token: {Token}", @event.Token);
            return;
        }

        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(_settings.CallbackTimeoutSeconds) };

            var callbackData = new
            {
                token = @event.Token,
                isSuccess = @event.IsSuccess,
                status = @event.Status.ToString(),
                amount = @event.Amount,
                rrn = @event.Rrn,
                reservationNumber = @event.ReservationNumber,
                processedAt = @event.ProcessedAt
            };

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(callbackData),
                Encoding.UTF8,
                "application/json");

            var response = await httpClient.PostAsync(@event.RedirectUrl, jsonContent);
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Callback sent successfully for token: {Token}", @event.Token);
            }
            else
            {
                _logger.LogWarning(
                    "Callback failed with status {StatusCode} for token: {Token}",
                    response.StatusCode,
                    @event.Token);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending callback for token: {Token}", @event.Token);
        }
    }

    private void LogPaymentEvent(PaymentProcessedEvent @event)
    {
        var logMessage = $"""
            ╔════════════════════════════════════════════════════╗
            ║          PAYMENT EVENT PROCESSED                   ║
            ╠════════════════════════════════════════════════════╣
            ║ Token:              {@event.Token}
            ║ Status:             {@event.Status}
            ║ Amount:             {@event.Amount}
            ║ Reservation:        {@event.ReservationNumber}
            ║ Phone:              {@event.PhoneNumber}
            ║ RRN:                {@event.Rrn ?? "N/A"}
            ║ Processed At:       {@event.ProcessedAt:yyyy-MM-dd HH:mm:ss}
            ╚════════════════════════════════════════════════════╝
            """;

        _logger.LogInformation(logMessage);
    }
}
