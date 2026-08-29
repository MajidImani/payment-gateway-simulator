using Shared.Enums;

namespace Shared.Events;

public record PaymentProcessedEvent
{
    public Guid Token { get; set; }
    public bool IsSuccess { get; set; }
    public string? Rrn { get; set; }
    public decimal Amount { get; set; }
    public string ReservationNumber { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string RedirectUrl { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
