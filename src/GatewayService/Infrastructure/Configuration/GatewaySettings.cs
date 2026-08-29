namespace GatewayService.Infrastructure.Configuration;

public class GatewaySettings
{
    public double SuccessRate { get; set; } = 0.80;
    public long RrnMin { get; set; } = 100_000_000_000;
    public long RrnMax { get; set; } = 999_999_999_999;
}

public class ApiSettings
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int Port { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string PaymentServiceUrl { get; set; } = string.Empty;
    public int HttpClientTimeoutSeconds { get; set; } = 30;
}
