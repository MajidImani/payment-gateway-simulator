using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.Configuration;
using Shared.Enums;

namespace PaymentService.Application.UseCases.ValidatePaymentToken;

public class ValidatePaymentTokenHandler : IRequestHandler<ValidatePaymentTokenRequest, ValidateTokenResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaymentSettings _paymentSettings;
    private readonly ILogger<ValidatePaymentTokenHandler> _logger;

    public ValidatePaymentTokenHandler(
        IUnitOfWork unitOfWork,
        PaymentSettings paymentSettings,
        ILogger<ValidatePaymentTokenHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _paymentSettings = paymentSettings;
        _logger = logger;
    }

    public async Task<ValidateTokenResponse> Handle(ValidatePaymentTokenRequest request, CancellationToken cancellationToken)
    {
        var transaction = await _unitOfWork.Transactions.GetByTokenAsync(request.Token.ToString());

        if (transaction == null)
        {
            _logger.LogWarning("Token validation failed - not found: {Token}", request.Token);
            return new ValidateTokenResponse
            {
                IsValid = false,
                Message = "توکن نامعتبر است"
            };
        }

        if (transaction.IsExpired(_paymentSettings.ExpirationMinutes))
        {
            transaction.Expire();
            _unitOfWork.Transactions.Update(transaction);
            await _unitOfWork.SaveChangesAsync();

            return new ValidateTokenResponse
            {
                IsValid = false,
                Status = PaymentStatus.Expired.ToString(),
                Amount = transaction.Amount,
                RedirectUrl = transaction.RedirectUrl,
                ReservationNumber = transaction.ReservationNumber,
                Message = "زمان پرداخت منقضی شده است"
            };
        }

        if (transaction.Status != PaymentStatus.Pending)
        {
            return new ValidateTokenResponse
            {
                IsValid = false,
                Status = transaction.Status.ToString(),
                Amount = transaction.Amount,
                RedirectUrl = transaction.RedirectUrl,
                ReservationNumber = transaction.ReservationNumber,
                Message = $"تراکنش در وضعیت {transaction.Status} قابل پردازش نیست"
            };
        }

        return new ValidateTokenResponse
        {
            IsValid = true,
            Status = PaymentStatus.Pending.ToString(),
            Amount = transaction.Amount,
            RedirectUrl = transaction.RedirectUrl,
            ReservationNumber = transaction.ReservationNumber,
            Message = "توکن معتبر است"
        };
    }
}
