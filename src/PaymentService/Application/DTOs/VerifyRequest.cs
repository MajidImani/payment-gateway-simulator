using System.ComponentModel.DataAnnotations;

namespace PaymentService.Application.DTOs;

/// <summary>
/// Application Layer: Verify Request DTO
/// Data Transfer Object for payment verification
/// </summary>
public class VerifyRequest
{
    [Required(ErrorMessage = "توکن الزامی است")]
    public Guid Token { get; set; }

    [Required(ErrorMessage = "کد برنامه الزامی است")]
    [MaxLength(50, ErrorMessage = "کد برنامه نمی‌تواند بیش از ۵۰ کاراکتر باشد")]
    public string AppCode { get; set; } = string.Empty;
}
