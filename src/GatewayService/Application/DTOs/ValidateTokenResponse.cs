namespace GatewayService.Application.DTOs;

public class ValidateTokenResponse
{
    public bool IsValid { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string ReservationNumber { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
