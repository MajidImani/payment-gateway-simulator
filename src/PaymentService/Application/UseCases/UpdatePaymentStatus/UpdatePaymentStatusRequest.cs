using MediatR;

namespace PaymentService.Application.UseCases.UpdatePaymentStatus;

/// <summary>
/// Application Layer: Update Payment Status Request
/// MediatR request for updating payment status
/// </summary>
public class UpdatePaymentStatusRequest : IRequest<bool>
{
    public Guid Token { get; set; }
    public bool IsSuccess { get; set; }
    public string? Rrn { get; set; }
}
