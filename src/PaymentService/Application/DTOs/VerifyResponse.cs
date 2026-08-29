namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Verify Response DTO
/// Data Transfer Object for payment verification response
/// </summary>
public class VerifyResponse
{
    public bool IsSuccess { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Rrn { get; set; }
    public string ReservationNumber { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
