namespace GatewayService.Application.DTOs;

public class PaymentPayResponse
{
    public bool IsSuccess { get; set; }
    public Guid Token { get; set; }
    public string? Rrn { get; set; }
    public decimal Amount { get; set; }
    public string Message { get; set; } = string.Empty;
    public string RedirectUrl { get; set; } = string.Empty;
}
