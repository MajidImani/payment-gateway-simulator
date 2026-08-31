using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Application.UseCases.CreatePaymentToken;
using PaymentService.Application.UseCases.ValidatePaymentToken;
using PaymentService.Application.UseCases.VerifyPayment;
using PaymentService.Application.UseCases.UpdatePaymentStatus;
using PaymentService.Application.UseCases.ExpireTransactions;

namespace PaymentService.Application.Services;

/// <summary>
/// Application Layer: Payment Application Service
/// Facade for use cases via MediatR
/// Orchestrates business logic using handlers
/// </summary>
public class PaymentApplicationService : IPaymentService
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentApplicationService> _logger;

    public PaymentApplicationService(IMediator mediator, ILogger<PaymentApplicationService> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<GetTokenResponse> GetTokenAsync(GetTokenRequest request)
    {
        try
        {
            // Delegate to Use Case Handler via MediatR
            var createTokenRequest = new CreatePaymentTokenRequest
            {
                TerminalNo = request.TerminalNo,
                Amount = request.Amount,
                RedirectUrl = request.RedirectUrl,
                ReservationNumber = request.ReservationNumber,
                PhoneNumber = request.PhoneNumber
            };

            var response = await _mediator.Send(createTokenRequest);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetTokenAsync");
            return new GetTokenResponse
            {
                IsSuccess = false,
                Message = "خطا در ایجاد توکن"
            };
        }
    }

    public async Task<ValidateTokenResponse> ValidateTokenAsync(Guid token)
    {
        try
        {
            return await _mediator.Send(new ValidatePaymentTokenRequest { Token = token });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ValidateTokenAsync");
            return new ValidateTokenResponse
            {
                IsValid = false,
                Message = "خطا در اعتبارسنجی توکن"
            };
        }
    }

    public async Task<VerifyResponse> VerifyAsync(VerifyRequest request)
    {
        try
        {
            // Delegate to Use Case Handler via MediatR
            var verifyRequest = new VerifyPaymentRequest
            {
                Token = request.Token,
                AppCode = request.AppCode
            };

            var response = await _mediator.Send(verifyRequest);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in VerifyAsync");
            return new VerifyResponse
            {
                IsSuccess = false,
                Message = "خطا در تایید پرداخت"
            };
        }
    }

    public async Task<bool> UpdateStatusAsync(UpdateStatusRequest request)
    {
        try
        {
            // Delegate to Use Case Handler via MediatR
            var updateStatusRequest = new UpdatePaymentStatusRequest
            {
                Token = request.Token,
                IsSuccess = request.IsSuccess,
                Rrn = request.Rrn
            };

            var result = await _mediator.Send(updateStatusRequest);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateStatusAsync");
            return false;
        }
    }

    public async Task ExpireOldTransactionsAsync()
    {
        try
        {
            // Delegate to Use Case Handler via MediatR
            var expireRequest = new ExpireTransactionsRequest();
            var count = await _mediator.Send(expireRequest);
            
            _logger.LogInformation($"Expired {count} transactions");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error expiring old transactions");
        }
    }
}
