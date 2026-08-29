namespace GatewayService.Domain.Repositories;

public interface IUnitOfWork : IAsyncDisposable
{
    IPaymentLogRepository PaymentLogs { get; }

    Task<int> SaveChangesAsync();
    Task<bool> BeginTransactionAsync();
    Task<bool> CommitAsync();
    Task<bool> RollbackAsync();
}
