using PaymentService.Application.DTOs;

namespace PaymentService.Application.Services;

/// <summary>
/// Application Layer: Payment Service Interface
/// </summary>
public interface IPaymentService
{
    Task<GetTokenResponse> GetTokenAsync(GetTokenRequest request);
    Task<ValidateTokenResponse> ValidateTokenAsync(Guid token);
    Task<VerifyResponse> VerifyAsync(VerifyRequest request);
    Task<bool> UpdateStatusAsync(UpdateStatusRequest request);
    Task ExpireOldTransactionsAsync();
}
