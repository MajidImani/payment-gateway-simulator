using PaymentService.Application.Services;

namespace PaymentService.Infrastructure.BackgroundJobs;

/// <summary>
/// Infrastructure Layer: Hangfire recurring job for token expiration
/// </summary>
public class PaymentExpirationJob
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentExpirationJob> _logger;

    public PaymentExpirationJob(IPaymentService paymentService, ILogger<PaymentExpirationJob> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    public async Task Execute()
    {
        try
        {
            _logger.LogInformation("Payment expiration job started");
            await _paymentService.ExpireOldTransactionsAsync();
            _logger.LogInformation("Payment expiration job completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Payment expiration job failed");
        }
    }
}
