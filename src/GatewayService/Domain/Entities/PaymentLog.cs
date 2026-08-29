namespace GatewayService.Domain.Entities;

/// <summary>
/// Domain Entity: PaymentLog
/// </summary>
public class PaymentLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Token { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsSuccess { get; set; }
    public string? Rrn { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;

    public static PaymentLog Create(string token, decimal amount, bool isSuccess, string? rrn)
    {
        return new PaymentLog
        {
            Token = token,
            Amount = amount,
            IsSuccess = isSuccess,
            Rrn = rrn,
            ProcessedAt = DateTime.UtcNow
        };
    }
}
