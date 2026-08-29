using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.Configuration;

namespace PaymentService.Application.UseCases.VerifyPayment;

/// <summary>
/// Application Layer: Verify Payment Handler
/// Use case implementation for payment verification
/// </summary>
public class VerifyPaymentHandler : IRequestHandler<VerifyPaymentRequest, VerifyResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaymentSettings _paymentSettings;
    private readonly ILogger<VerifyPaymentHandler> _logger;

    public VerifyPaymentHandler(
        IUnitOfWork unitOfWork,
        PaymentSettings paymentSettings,
        ILogger<VerifyPaymentHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _paymentSettings = paymentSettings;
        _logger = logger;
    }

    public async Task<VerifyResponse> Handle(VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await _unitOfWork.Transactions
                .GetByTokenAsync(request.Token.ToString());

            if (transaction == null)
            {
                _logger.LogWarning("Invalid token: {Token}", request.Token);
                return new VerifyResponse
                {
                    IsSuccess = false,
                    Message = "توکن نامعتبر است"
                };
            }

            if (transaction.IsExpired(_paymentSettings.ExpirationMinutes))
            {
                transaction.Expire();
                _unitOfWork.Transactions.Update(transaction);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Token expired: {Token}", request.Token);

                return new VerifyResponse
                {
                    IsSuccess = false,
                    Status = "Expired",
                    Amount = transaction.Amount,
                    ReservationNumber = transaction.ReservationNumber,
                    Message = "زمان پرداخت منقضی شده است"
                };
            }

            transaction.SetAppCode(request.AppCode);
            _unitOfWork.Transactions.Update(transaction);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Payment verified: {Token} with Status: {Status}",
                request.Token,
                transaction.Status);

            var statusText = transaction.Status.ToString();
            return new VerifyResponse
            {
                IsSuccess = transaction.Status.ToString() == "Success",
                Status = statusText,
                Amount = transaction.Amount,
                Rrn = transaction.Rrn,
                ReservationNumber = transaction.ReservationNumber,
                Message = transaction.Status.ToString() == "Success"
                    ? "پرداخت با موفقیت تایید شد"
                    : "پرداخت ناموفق بود"
            };
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Invalid operation: {Message}", ex.Message);
            return new VerifyResponse
            {
                IsSuccess = false,
                Message = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying payment");
            return new VerifyResponse
            {
                IsSuccess = false,
                Message = "خطا در تایید پرداخت"
            };
        }
    }
}
