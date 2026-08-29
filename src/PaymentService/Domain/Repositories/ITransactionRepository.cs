using PaymentService.Domain.Entities;
using Shared.Enums;

namespace PaymentService.Domain.Repositories;

/// <summary>
/// Domain Repository Interface
/// Defines contract for transaction data access
/// </summary>
public interface ITransactionRepository : IRepository<Transaction>
{
    Task<Transaction?> GetByTokenAsync(string token);
    Task<List<Transaction>> GetExpiredTransactionsAsync(int expirationMinutes);
    Task<List<Transaction>> GetByTerminalAsync(string terminalNo);
    Task<List<Transaction>> GetByStatusAsync(PaymentStatus status);
    Task UpdateStatusAsync(Guid transactionId, PaymentStatus status, string? rrn = null);
}
