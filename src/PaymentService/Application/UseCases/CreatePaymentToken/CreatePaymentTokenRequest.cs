using MediatR;
using PaymentService.Application.DTOs;

namespace PaymentService.Application.UseCases.CreatePaymentToken;

/// <summary>
/// Application Layer: Create Payment Token Request
/// MediatR request for creating payment token
/// </summary>
public class CreatePaymentTokenRequest : IRequest<GetTokenResponse>
{
    public string TerminalNo { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string ReservationNumber { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}
