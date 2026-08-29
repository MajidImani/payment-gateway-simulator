using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.Configuration;
using Shared.Enums;

namespace PaymentService.Application.UseCases.CreatePaymentToken;

/// <summary>
/// Application Layer: Create Payment Token Handler
/// Use case implementation for token creation
/// </summary>
public class CreatePaymentTokenHandler : IRequestHandler<CreatePaymentTokenRequest, GetTokenResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ApiSettings _apiSettings;
    private readonly ILogger<CreatePaymentTokenHandler> _logger;

    public CreatePaymentTokenHandler(
        IUnitOfWork unitOfWork,
        ApiSettings apiSettings,
        ILogger<CreatePaymentTokenHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _apiSettings = apiSettings;
        _logger = logger;
    }

    public async Task<GetTokenResponse> Handle(CreatePaymentTokenRequest request, CancellationToken cancellationToken)
    {
        try
        {
            Transaction.ValidateCreationData(
                request.TerminalNo,
                request.Amount,
                request.PhoneNumber,
                request.RedirectUrl);

            var token = Guid.NewGuid().ToString();
            var transaction = new Transaction
            {
                TerminalNo = request.TerminalNo,
                Amount = request.Amount,
                RedirectUrl = request.RedirectUrl,
                ReservationNumber = request.ReservationNumber,
                PhoneNumber = request.PhoneNumber,
                Token = token,
                Status = PaymentStatus.Pending
            };

            await _unitOfWork.Transactions.AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Token created successfully: {Token} for Terminal: {Terminal}",
                token,
                request.TerminalNo);

            return new GetTokenResponse
            {
                IsSuccess = true,
                Token = token,
                GatewayUrl = $"{_apiSettings.GatewayServiceUrl}/api/gateway/pay/{token}",
                Message = "توکن با موفقیت ایجاد شد"
            };
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error: {Message}", ex.Message);
            return new GetTokenResponse
            {
                IsSuccess = false,
                Message = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating token");
            return new GetTokenResponse
            {
                IsSuccess = false,
                Message = "خطا در ایجاد توکن"
            };
        }
    }
}
