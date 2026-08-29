using MediatR;
using PaymentService.Application.DTOs;

namespace PaymentService.Application.UseCases.VerifyPayment;

/// <summary>
/// Application Layer: Verify Payment Request
/// MediatR request for verifying payment status
/// </summary>
public class VerifyPaymentRequest : IRequest<VerifyResponse>
{
    public Guid Token { get; set; }
    public string AppCode { get; set; } = string.Empty;
}
