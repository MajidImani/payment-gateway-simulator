using System.ComponentModel.DataAnnotations;
using Shared.Validation;

namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Get Token Request DTO
/// Data Transfer Object for token creation
/// </summary>
public class GetTokenRequest
{
    [Required(ErrorMessage = "شماره ترمینال الزامی است")]
    [MaxLength(50, ErrorMessage = "شماره ترمینال نمی‌تواند بیش از ۵۰ کاراکتر باشد")]
    public string TerminalNo { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "79228162514264337593543950335", ErrorMessage = "مبلغ باید بزرگتر از صفر باشد")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "آدرس بازگشت الزامی است")]
    [HttpUrl(ErrorMessage = "آدرس بازگشت باید یک URL معتبر با پروتکل http یا https باشد")]
    public string RedirectUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "شماره رزرو الزامی است")]
    [MaxLength(50, ErrorMessage = "شماره رزرو نمی‌تواند بیش از ۵۰ کاراکتر باشد")]
    public string ReservationNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "شماره موبایل الزامی است")]
    [RegularExpression(ValidationPatterns.IranianMobile, ErrorMessage = "شماره موبایل باید در فرمت معتبر ایرانی باشد (مثال: 09123456789)")]
    [MaxLength(20, ErrorMessage = "شماره موبایل نمی‌تواند بیش از ۲۰ کاراکتر باشد")]
    public string PhoneNumber { get; set; } = string.Empty;
}
