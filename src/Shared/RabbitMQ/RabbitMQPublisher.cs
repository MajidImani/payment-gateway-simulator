using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Shared.RabbitMQ;

public interface IRabbitMQPublisher
{
    Task PublishAsync<T>(T message, string exchangeName, string routingKey) where T : class;
}

public class RabbitMQPublisher : IRabbitMQPublisher
{
    private readonly RabbitMQConfig _config;

    public RabbitMQPublisher(RabbitMQConfig config)
    {
        _config = config;
    }

    public Task PublishAsync<T>(T message, string exchangeName, string routingKey) where T : class
    {
        var factory = new ConnectionFactory
        {
            HostName = _config.Host,
            Port = _config.Port,
            UserName = _config.Username,
            Password = _config.Password
        };

        try
        {
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.ExchangeDeclare(exchangeName, ExchangeType.Direct, durable: true);

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;

            channel.BasicPublish(
                exchange: exchangeName,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to publish message to RabbitMQ: {ex.Message}", ex);
        }
    }
}
