using System.Text.RegularExpressions;
using Shared.Enums;
using Shared.Validation;

namespace PaymentService.Domain.Entities;

/// <summary>
/// Domain Entity: Transaction
/// Contains all business logic related to payment transaction
/// </summary>
public class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TerminalNo { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string ReservationNumber { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string? Rrn { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? AppCode { get; set; }

    private static readonly Regex IranianMobileRegex = new(
        ValidationPatterns.IranianMobile,
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Domain Business Logic: Check if transaction has expired
    /// </summary>
    public bool IsExpired(int expirationMinutes) => 
        Status == PaymentStatus.Pending && 
        (DateTime.UtcNow - CreatedAt).TotalMinutes > expirationMinutes;

    /// <summary>
    /// Domain Business Logic: Check if token is valid (not expired, not processed)
    /// </summary>
    public bool IsValid(int expirationMinutes) => 
        !IsExpired(expirationMinutes) && Status == PaymentStatus.Pending;

    /// <summary>
    /// Domain Business Logic: Mark transaction as completed
    /// </summary>
    public void Complete(PaymentStatus finalStatus, string? rrn = null)
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot complete transaction with status {Status}");

        Status = finalStatus;
        Rrn = rrn;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Domain Business Logic: Mark transaction as expired
    /// </summary>
    public void Expire()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException("Cannot expire non-pending transaction");

        Status = PaymentStatus.Expired;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Domain Business Logic: Set verification code
    /// </summary>
    public void SetAppCode(string appCode)
    {
        if (string.IsNullOrWhiteSpace(appCode))
            throw new ArgumentException("AppCode cannot be empty");

        AppCode = appCode;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Domain Business Logic: Validate transaction data
    /// </summary>
    public static void ValidateCreationData(string terminalNo, decimal amount, string phoneNumber, string redirectUrl)
    {
        if (string.IsNullOrWhiteSpace(terminalNo))
            throw new ArgumentException("Terminal number cannot be empty");

        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than 0");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number cannot be empty");

        if (!IranianMobileRegex.IsMatch(phoneNumber))
            throw new ArgumentException("Phone number must be a valid Iranian mobile number");

        if (string.IsNullOrWhiteSpace(redirectUrl))
            throw new ArgumentException("Redirect URL cannot be empty");

        if (!Uri.TryCreate(redirectUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host))
            throw new ArgumentException("Redirect URL must be a valid HTTP or HTTPS address");
    }

    /// <summary>
    /// Domain Business Logic: Get transaction summary
    /// </summary>
    public TransactionSummary GetSummary(int expirationMinutes) => new()
    {
        Id = Id,
        Token = Token,
        Amount = Amount,
        Status = Status,
        Rrn = Rrn,
        ReservationNumber = ReservationNumber,
        IsValid = IsValid(expirationMinutes),
        IsExpired = IsExpired(expirationMinutes),
        MinutesElapsed = (int)(DateTime.UtcNow - CreatedAt).TotalMinutes
    };
}

/// <summary>
/// Value Object: Transaction Summary
/// </summary>
public record TransactionSummary
{
    public Guid Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Rrn { get; set; }
    public string ReservationNumber { get; set; } = string.Empty;
    public bool IsValid { get; set; }
    public bool IsExpired { get; set; }
    public int MinutesElapsed { get; set; }
}
