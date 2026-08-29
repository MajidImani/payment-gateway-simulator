namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Get Token Response DTO
/// Data Transfer Object for token creation response
/// </summary>
public class GetTokenResponse
{
    public bool IsSuccess { get; set; }
    public string? Token { get; set; }
    public string? GatewayUrl { get; set; }
    public string Message { get; set; } = string.Empty;
}
