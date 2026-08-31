using System.Net.Http.Json;
using GatewayService.Application.DTOs;
using GatewayService.Domain.Entities;
using GatewayService.Domain.Repositories;
using GatewayService.Infrastructure.Configuration;

namespace GatewayService.Application.Services;

/// <summary>
/// Application Layer: Gateway payment simulation service
/// </summary>
public class GatewayApplicationService : IGatewayService
{
    private readonly HttpClient _httpClient;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ApiSettings _apiSettings;
    private readonly GatewaySettings _gatewaySettings;
    private readonly ILogger<GatewayApplicationService> _logger;

    public GatewayApplicationService(
        HttpClient httpClient,
        IUnitOfWork unitOfWork,
        ApiSettings apiSettings,
        GatewaySettings gatewaySettings,
        ILogger<GatewayApplicationService> logger)
    {
        _httpClient = httpClient;
        _unitOfWork = unitOfWork;
        _apiSettings = apiSettings;
        _gatewaySettings = gatewaySettings;
        _logger = logger;
    }

    public async Task<PaymentPayResponse> ProcessPaymentAsync(Guid token)
    {
        try
        {
            var validation = await ValidateTokenAsync(token);
            if (!validation.IsValid)
            {
                return new PaymentPayResponse
                {
                    IsSuccess = false,
                    Token = token,
                    Amount = validation.Amount,
                    RedirectUrl = validation.RedirectUrl,
                    Message = validation.Message
                };
            }

            var response = new PaymentPayResponse
            {
                Token = token,
                Amount = validation.Amount,
                RedirectUrl = validation.RedirectUrl
            };

            var isSuccessful = Random.Shared.NextDouble() < _gatewaySettings.SuccessRate;
            var paymentServiceUrl = _apiSettings.PaymentServiceUrl;

            if (isSuccessful)
            {
                var rrn = GenerateRrn();
                response.IsSuccess = true;
                response.Rrn = rrn;
                response.Message = "پرداخت با موفقیت انجام شد";
                await NotifyPaymentServiceAsync(paymentServiceUrl, token, true, rrn);
            }
            else
            {
                response.IsSuccess = false;
                response.Message = "پرداخت ناموفق بود";
                await NotifyPaymentServiceAsync(paymentServiceUrl, token, false, null);
            }

            try
            {
                var paymentLog = PaymentLog.Create(
                    token.ToString(),
                    response.Amount,
                    isSuccessful,
                    response.Rrn);

                await _unitOfWork.PaymentLogs.AddAsync(paymentLog);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging payment to database");
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment for token: {Token}", token);
            return new PaymentPayResponse
            {
                IsSuccess = false,
                Token = token,
                Message = "خطای پرداخت"
            };
        }
    }

    private async Task<ValidateTokenResponse> ValidateTokenAsync(Guid token)
    {
        try
        {
            var response = await _httpClient.GetAsync(
                $"{_apiSettings.PaymentServiceUrl}/api/payment/validate/{token}");

            if (response.IsSuccessStatusCode)
            {
                var validation = await response.Content.ReadFromJsonAsync<ValidateTokenResponse>();
                return validation ?? new ValidateTokenResponse
                {
                    IsValid = false,
                    Message = "پاسخ نامعتبر از Payment Service"
                };
            }

            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var validation = await response.Content.ReadFromJsonAsync<ValidateTokenResponse>();
                if (validation != null)
                {
                    return validation;
                }
            }

            _logger.LogError("Token validation failed with status {StatusCode} for token: {Token}",
                response.StatusCode, token);

            return new ValidateTokenResponse
            {
                IsValid = false,
                Message = "خطا در اعتبارسنجی توکن"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating token: {Token}", token);
            return new ValidateTokenResponse
            {
                IsValid = false,
                Message = "خطا در ارتباط با Payment Service"
            };
        }
    }

    private async Task NotifyPaymentServiceAsync(string paymentServiceUrl, Guid token, bool isSuccess, string? rrn)
    {
        try
        {
            var updateRequest = new { token, isSuccess, rrn };
            var jsonContent = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(updateRequest),
                System.Text.Encoding.UTF8,
                "application/json");

            var updateResponse = await _httpClient.PostAsync(
                $"{paymentServiceUrl}/api/payment/update-status",
                jsonContent);

            if (!updateResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to update payment status for token: {Token}", token);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating payment status for token: {Token}", token);
        }
    }

    private string GenerateRrn()
    {
        return Random.Shared.NextInt64(_gatewaySettings.RrnMin, _gatewaySettings.RrnMax).ToString();
    }
}
