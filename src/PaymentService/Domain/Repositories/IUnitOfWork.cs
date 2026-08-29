namespace PaymentService.Domain.Repositories;

/// <summary>
/// Domain Unit of Work Interface
/// Manages multiple repositories and transactions
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    ITransactionRepository Transactions { get; }
    
    Task<int> SaveChangesAsync();
    Task<bool> BeginTransactionAsync();
    Task<bool> CommitAsync();
    Task<bool> RollbackAsync();
}
