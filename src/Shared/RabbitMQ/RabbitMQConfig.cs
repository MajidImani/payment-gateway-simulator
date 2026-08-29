namespace Shared.RabbitMQ;

public class RabbitMQConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string PaymentEventExchange { get; set; } = "payment.exchange";
    public string PaymentEventQueue { get; set; } = "payment.events";
    public string PaymentEventRoutingKey { get; set; } = "payment.processed";
}
