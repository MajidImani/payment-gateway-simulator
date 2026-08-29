using Microsoft.EntityFrameworkCore;
using GatewayService.Domain.Entities;
using GatewayService.Domain.Repositories;

namespace GatewayService.Infrastructure.Data.Repositories;

public class PaymentLogRepository : Repository<PaymentLog>, IPaymentLogRepository
{
    public PaymentLogRepository(GatewayDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<PaymentLog?> GetByTokenAsync(string token) =>
        await _dbSet.FirstOrDefaultAsync(p => p.Token == token);

    public async Task<List<PaymentLog>> GetSuccessfulPaymentsAsync() =>
        await _dbSet.Where(p => p.IsSuccess).OrderByDescending(p => p.ProcessedAt).ToListAsync();

    public async Task<List<PaymentLog>> GetFailedPaymentsAsync() =>
        await _dbSet.Where(p => !p.IsSuccess).OrderByDescending(p => p.ProcessedAt).ToListAsync();

    public async Task<decimal> GetTotalAmountAsync() => await _dbSet.SumAsync(p => p.Amount);

    public async Task<int> GetSuccessRateAsync()
    {
        var total = await _dbSet.CountAsync();
        if (total == 0) return 0;
        var successful = await _dbSet.CountAsync(p => p.IsSuccess);
        return (successful * 100) / total;
    }
}
