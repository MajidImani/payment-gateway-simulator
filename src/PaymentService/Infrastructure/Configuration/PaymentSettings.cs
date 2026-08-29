namespace PaymentService.Infrastructure.Configuration;

public class PaymentSettings
{
    public int ExpirationMinutes { get; set; } = 2;
    public string ExpirationJobCron { get; set; } = "*/30 * * * * *";
}

public class ApiSettings
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int Port { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string GatewayServiceUrl { get; set; } = string.Empty;
}
