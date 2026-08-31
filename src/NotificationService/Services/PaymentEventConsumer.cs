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
    private const string RetryCountHeader = "x-retry-count";

    private readonly RabbitMQConfig _config;
    private readonly NotificationSettings _settings;
    private readonly IProcessedEventTracker _processedEventTracker;
    private readonly ILogger<PaymentEventConsumer> _logger;

    public PaymentEventConsumer(
        RabbitMQConfig config,
        NotificationSettings settings,
        IProcessedEventTracker processedEventTracker,
        ILogger<PaymentEventConsumer> logger)
    {
        _config = config;
        _settings = settings;
        _processedEventTracker = processedEventTracker;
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
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            DeclareTopology(channel);

            _logger.LogInformation("RabbitMQ consumer started, waiting for messages...");

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
            {
                var retryCount = GetRetryCount(ea.BasicProperties);

                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var @event = JsonSerializer.Deserialize<PaymentProcessedEvent>(json);

                    if (@event == null)
                    {
                        _logger.LogWarning("Received null or invalid payment event - sending to DLQ");
                        channel.BasicNack(ea.DeliveryTag, false, false);
                        return;
                    }

                    var eventKey = BuildEventKey(@event);
                    if (!_processedEventTracker.TryMarkProcessed(eventKey))
                    {
                        _logger.LogInformation("Duplicate event skipped for token: {Token}", @event.Token);
                        channel.BasicAck(ea.DeliveryTag, false);
                        return;
                    }

                    var callbackResult = await HandlePaymentEventAsync(@event);

                    switch (callbackResult)
                    {
                        case CallbackResult.Success:
                        case CallbackResult.PermanentFailure:
                            channel.BasicAck(ea.DeliveryTag, false);
                            break;

                        case CallbackResult.TransientFailure when retryCount < _settings.MaxRetryAttempts:
                            RepublishWithRetry(channel, ea, retryCount + 1);
                            channel.BasicAck(ea.DeliveryTag, false);
                            break;

                        default:
                            _logger.LogWarning(
                                "Max retries reached for token {Token}, sending to DLQ",
                                @event.Token);
                            channel.BasicNack(ea.DeliveryTag, false, false);
                            break;
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Invalid message payload - sending to DLQ");
                    channel.BasicNack(ea.DeliveryTag, false, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error processing payment event");

                    if (retryCount < _settings.MaxRetryAttempts)
                    {
                        RepublishWithRetry(channel, ea, retryCount + 1);
                        channel.BasicAck(ea.DeliveryTag, false);
                    }
                    else
                    {
                        channel.BasicNack(ea.DeliveryTag, false, false);
                    }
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

    private void DeclareTopology(IModel channel)
    {
        channel.ExchangeDeclare(_config.PaymentEventExchange, ExchangeType.Direct, durable: true);
        channel.ExchangeDeclare(_config.DeadLetterExchange, ExchangeType.Direct, durable: true);

        var queueArgs = new Dictionary<string, object>
        {
            { "x-dead-letter-exchange", _config.DeadLetterExchange },
            { "x-dead-letter-routing-key", _config.DeadLetterRoutingKey }
        };

        channel.QueueDeclare(
            _config.PaymentEventQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs);

        channel.QueueDeclare(
            _config.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false);

        channel.QueueBind(
            _config.PaymentEventQueue,
            _config.PaymentEventExchange,
            _config.PaymentEventRoutingKey);

        channel.QueueBind(
            _config.DeadLetterQueue,
            _config.DeadLetterExchange,
            _config.DeadLetterRoutingKey);
    }

    private static int GetRetryCount(IBasicProperties? properties)
    {
        if (properties?.Headers == null ||
            !properties.Headers.TryGetValue(RetryCountHeader, out var value) ||
            value == null)
        {
            return 0;
        }

        return value switch
        {
            int intValue => intValue,
            byte byteValue => byteValue,
            long longValue => (int)longValue,
            _ => 0
        };
    }

    private static void RepublishWithRetry(IModel channel, BasicDeliverEventArgs ea, int retryCount)
    {
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.Headers = new Dictionary<string, object>
        {
            { RetryCountHeader, retryCount }
        };

        channel.BasicPublish(
            exchange: ea.Exchange,
            routingKey: ea.RoutingKey,
            basicProperties: properties,
            body: ea.Body.ToArray());
    }

    private static string BuildEventKey(PaymentProcessedEvent @event) =>
        $"{@event.Token}:{@event.Status}:{@event.ProcessedAt:O}";

    private async Task<CallbackResult> HandlePaymentEventAsync(PaymentProcessedEvent @event)
    {
        _logger.LogInformation(
            "Processing payment event - Token: {Token}, IsSuccess: {IsSuccess}",
            @event.Token,
            @event.IsSuccess);

        LogPaymentEvent(@event);

        if (string.IsNullOrEmpty(@event.RedirectUrl))
        {
            _logger.LogWarning("No redirect URL for token: {Token}", @event.Token);
            return CallbackResult.Success;
        }

        return await SendCallbackAsync(@event);
    }

    private async Task<CallbackResult> SendCallbackAsync(PaymentProcessedEvent @event)
    {
        try
        {
            using var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(_settings.CallbackTimeoutSeconds)
            };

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
                return CallbackResult.Success;
            }

            if ((int)response.StatusCode >= 500)
            {
                _logger.LogWarning(
                    "Transient callback failure {StatusCode} for token: {Token}",
                    response.StatusCode,
                    @event.Token);
                return CallbackResult.TransientFailure;
            }

            _logger.LogWarning(
                "Permanent callback failure {StatusCode} for token: {Token}",
                response.StatusCode,
                @event.Token);
            return CallbackResult.PermanentFailure;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Callback timeout for token: {Token}", @event.Token);
            return CallbackResult.TransientFailure;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Callback network error for token: {Token}", @event.Token);
            return CallbackResult.TransientFailure;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected callback error for token: {Token}", @event.Token);
            return CallbackResult.TransientFailure;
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

    private enum CallbackResult
    {
        Success,
        TransientFailure,
        PermanentFailure
    }
}
