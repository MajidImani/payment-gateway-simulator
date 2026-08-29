using Microsoft.EntityFrameworkCore.Storage;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.Data.Repositories;

namespace PaymentService.Infrastructure.Data.UnitOfWork;

/// <summary>
/// Infrastructure Layer: Unit of Work Implementation
/// Manages multiple repositories and database transactions
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly PaymentDbContext _dbContext;
    private IDbContextTransaction? _transaction;
    private ITransactionRepository? _transactionRepository;

    public UnitOfWork(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public ITransactionRepository Transactions =>
        _transactionRepository ??= new TransactionRepository(_dbContext);

    public async Task<int> SaveChangesAsync()
    {
        return await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> BeginTransactionAsync()
    {
        _transaction = await _dbContext.Database.BeginTransactionAsync();
        return true;
    }

    public async Task<bool> CommitAsync()
    {
        try
        {
            await _dbContext.SaveChangesAsync();
            await _transaction?.CommitAsync()!;
            return true;
        }
        catch
        {
            await RollbackAsync();
            throw;
        }
    }

    public async Task<bool> RollbackAsync()
    {
        try
        {
            await _transaction?.RollbackAsync()!;
            return true;
        }
        finally
        {
            _transaction?.Dispose();
            _transaction = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction != null)
        {
            await _transaction.DisposeAsync();
        }
        await _dbContext.DisposeAsync();
    }
}
