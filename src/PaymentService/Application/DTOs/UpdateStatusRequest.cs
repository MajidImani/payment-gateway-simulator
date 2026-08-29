namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Update Status Request DTO
/// </summary>
public class UpdateStatusRequest
{
    public Guid Token { get; set; }
    public bool IsSuccess { get; set; }
    public string? Rrn { get; set; }
}
