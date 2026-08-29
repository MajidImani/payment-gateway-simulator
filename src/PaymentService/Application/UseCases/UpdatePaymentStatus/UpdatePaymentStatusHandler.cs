using MediatR;
using PaymentService.Domain.Repositories;
using Shared.Enums;
using Shared.RabbitMQ;
using Shared.Events;

namespace PaymentService.Application.UseCases.UpdatePaymentStatus;

/// <summary>
/// Application Layer: Update Payment Status Handler
/// Use case implementation for status update and event publishing
/// </summary>
public class UpdatePaymentStatusHandler : IRequestHandler<UpdatePaymentStatusRequest, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRabbitMQPublisher _rabbitMQPublisher;
    private readonly ILogger<UpdatePaymentStatusHandler> _logger;

    public UpdatePaymentStatusHandler(
        IUnitOfWork unitOfWork,
        IRabbitMQPublisher rabbitMQPublisher,
        ILogger<UpdatePaymentStatusHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _rabbitMQPublisher = rabbitMQPublisher;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdatePaymentStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await _unitOfWork.Transactions
                .GetByTokenAsync(request.Token.ToString());

            if (transaction == null)
            {
                _logger.LogWarning("Transaction not found for token: {Token}", request.Token);
                return false;
            }

            var finalStatus = request.IsSuccess ? PaymentStatus.Success : PaymentStatus.Failed;

            transaction.Complete(finalStatus, request.Rrn);

            _unitOfWork.Transactions.Update(transaction);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Transaction status updated: {Token} -> {Status}",
                request.Token,
                finalStatus);

            await PublishPaymentProcessedEventAsync(transaction);

            return true;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError("Invalid operation: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating payment status");
            return false;
        }
    }

    /// <summary>
    /// Helper method: Publish event to RabbitMQ
    /// </summary>
    private async Task PublishPaymentProcessedEventAsync(Domain.Entities.Transaction transaction)
    {
        try
        {
            var @event = new PaymentProcessedEvent
            {
                Token = Guid.Parse(transaction.Token),
                IsSuccess = transaction.Status == PaymentStatus.Success,
                Rrn = transaction.Rrn,
                Amount = transaction.Amount,
                ReservationNumber = transaction.ReservationNumber,
                PhoneNumber = transaction.PhoneNumber,
                RedirectUrl = transaction.RedirectUrl,
                Status = transaction.Status,
                ProcessedAt = DateTime.UtcNow
            };

            await _rabbitMQPublisher.PublishAsync(
                @event,
                "payment.exchange",
                "payment.processed");

            _logger.LogInformation(
                "Payment processed event published: {Token}",
                transaction.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish payment event");
        }
    }
}
