namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Verify Request DTO
/// Data Transfer Object for payment verification
/// </summary>
public class VerifyRequest
{
    public Guid Token { get; set; }
    public string AppCode { get; set; } = string.Empty;
}
