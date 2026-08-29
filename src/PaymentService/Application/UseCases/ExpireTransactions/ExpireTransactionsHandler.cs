using MediatR;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.Configuration;

namespace PaymentService.Application.UseCases.ExpireTransactions;

/// <summary>
/// Application Layer: Expire Transactions Handler
/// Use case implementation for background job expiration task
/// </summary>
public class ExpireTransactionsHandler : IRequestHandler<ExpireTransactionsRequest, int>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaymentSettings _paymentSettings;
    private readonly ILogger<ExpireTransactionsHandler> _logger;

    public ExpireTransactionsHandler(
        IUnitOfWork unitOfWork,
        PaymentSettings paymentSettings,
        ILogger<ExpireTransactionsHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _paymentSettings = paymentSettings;
        _logger = logger;
    }

    public async Task<int> Handle(ExpireTransactionsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var expiredTransactions = await _unitOfWork.Transactions
                .GetExpiredTransactionsAsync(_paymentSettings.ExpirationMinutes);

            if (!expiredTransactions.Any())
            {
                _logger.LogDebug("No expired transactions found");
                return 0;
            }

            _logger.LogInformation("Found {Count} expired transactions", expiredTransactions.Count);

            foreach (var transaction in expiredTransactions)
            {
                transaction.Expire();
            }

            _unitOfWork.Transactions.UpdateRange(expiredTransactions);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Successfully expired {Count} transactions",
                expiredTransactions.Count);

            return expiredTransactions.Count;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError("Invalid operation: {Message}", ex.Message);
            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error expiring transactions");
            return 0;
        }
    }
}
