using MediatR;

namespace PaymentService.Application.UseCases.ExpireTransactions;

/// <summary>
/// Application Layer: Expire Transactions Request
/// MediatR request for background job expiration task
/// </summary>
public class ExpireTransactionsRequest : IRequest<int>
{
}
