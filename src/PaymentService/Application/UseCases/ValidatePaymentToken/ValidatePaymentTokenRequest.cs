using MediatR;
using PaymentService.Application.DTOs;

namespace PaymentService.Application.UseCases.ValidatePaymentToken;

public class ValidatePaymentTokenRequest : IRequest<ValidateTokenResponse>
{
    public Guid Token { get; set; }
}
