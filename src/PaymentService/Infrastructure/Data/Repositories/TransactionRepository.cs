using Microsoft.EntityFrameworkCore;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Repositories;
using Shared.Enums;

namespace PaymentService.Infrastructure.Data.Repositories;

/// <summary>
/// Infrastructure Layer: Transaction Repository Implementation
/// Implements transaction-specific data access logic
/// </summary>
public class TransactionRepository : Repository<Transaction>, ITransactionRepository
{
    public TransactionRepository(PaymentDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Transaction?> GetByTokenAsync(string token)
    {
        return await _dbSet.FirstOrDefaultAsync(t => t.Token == token);
    }

    public async Task<List<Transaction>> GetExpiredTransactionsAsync(int expirationMinutes)
    {
        var cutoffTime = DateTime.UtcNow.AddMinutes(-expirationMinutes);
        return await _dbSet
            .Where(t => t.Status == PaymentStatus.Pending && t.CreatedAt < cutoffTime)
            .ToListAsync();
    }

    public async Task<List<Transaction>> GetByTerminalAsync(string terminalNo)
    {
        return await _dbSet
            .Where(t => t.TerminalNo == terminalNo)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Transaction>> GetByStatusAsync(PaymentStatus status)
    {
        return await _dbSet
            .Where(t => t.Status == status)
            .ToListAsync();
    }

    public async Task UpdateStatusAsync(Guid transactionId, PaymentStatus status, string? rrn = null)
    {
        var transaction = await GetByIdAsync(transactionId);
        if (transaction != null)
        {
            transaction.Status = status;
            transaction.UpdatedAt = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(rrn))
            {
                transaction.Rrn = rrn;
            }
            Update(transaction);
        }
    }
}
