using GatewayService.Domain.Entities;

namespace GatewayService.Domain.Repositories;

public interface IPaymentLogRepository : IRepository<PaymentLog>
{
    Task<PaymentLog?> GetByTokenAsync(string token);
    Task<List<PaymentLog>> GetSuccessfulPaymentsAsync();
    Task<List<PaymentLog>> GetFailedPaymentsAsync();
    Task<decimal> GetTotalAmountAsync();
    Task<int> GetSuccessRateAsync();
}
