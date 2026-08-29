using GatewayService.Application.DTOs;

namespace GatewayService.Application.Services;

public interface IGatewayService
{
    Task<PaymentPayResponse> ProcessPaymentAsync(Guid token);
}
