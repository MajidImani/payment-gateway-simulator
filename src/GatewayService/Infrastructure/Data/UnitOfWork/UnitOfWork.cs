using Microsoft.EntityFrameworkCore.Storage;
using GatewayService.Domain.Repositories;
using GatewayService.Infrastructure.Data.Repositories;

namespace GatewayService.Infrastructure.Data.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly GatewayDbContext _dbContext;
    private IDbContextTransaction? _transaction;
    private IPaymentLogRepository? _paymentLogRepository;

    public UnitOfWork(GatewayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IPaymentLogRepository PaymentLogs =>
        _paymentLogRepository ??= new PaymentLogRepository(_dbContext);

    public async Task<int> SaveChangesAsync() => await _dbContext.SaveChangesAsync();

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
            if (_transaction != null)
                await _transaction.CommitAsync();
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
            if (_transaction != null)
                await _transaction.RollbackAsync();
            return true;
        }
        finally
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction != null)
            await _transaction.DisposeAsync();
        await _dbContext.DisposeAsync();
    }
}
