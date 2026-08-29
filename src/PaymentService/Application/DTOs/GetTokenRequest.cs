namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Get Token Request DTO
/// Data Transfer Object for token creation
/// </summary>
public class GetTokenRequest
{
    public string TerminalNo { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string ReservationNumber { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}
