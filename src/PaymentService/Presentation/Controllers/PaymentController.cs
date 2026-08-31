using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.DTOs;
using PaymentService.Application.Services;
using Shared.Models;

namespace PaymentService.Presentation.Controllers;

/// <summary>
/// Presentation Layer: Payment Controller
/// HTTP API endpoints for payment operations
/// </summary>
[ApiController]
[Route("api/payment")]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        IPaymentService paymentService,
        ILogger<PaymentController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpPost("get-token")]
    public async Task<IActionResult> GetToken([FromBody] GetTokenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ApiResponse { IsSuccess = false, Message = GetModelStateError() });
        }

        var response = await _paymentService.GetTokenAsync(request);
        if (!response.IsSuccess)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    [HttpGet("validate/{token:guid}")]
    public async Task<IActionResult> ValidateToken(Guid token)
    {
        if (token == Guid.Empty)
        {
            return BadRequest(new ValidateTokenResponse
            {
                IsValid = false,
                Message = "توکن نامعتبر است"
            });
        }

        var response = await _paymentService.ValidateTokenAsync(token);
        if (!response.IsValid)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify([FromBody] VerifyRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new VerifyResponse
            {
                IsSuccess = false,
                Message = GetModelStateError()
            });
        }

        if (request.Token == Guid.Empty)
        {
            return BadRequest(new VerifyResponse
            {
                IsSuccess = false,
                Message = "توکن نامعتبر است"
            });
        }

        var response = await _paymentService.VerifyAsync(request);
        return Ok(response);
    }

    [HttpPost("update-status")]
    public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusRequest request)
    {
        var success = await _paymentService.UpdateStatusAsync(request);
        if (!success)
        {
            return BadRequest(new ApiResponse { IsSuccess = false, Message = "توکن نامعتبر است" });
        }

        return Ok(new ApiResponse { IsSuccess = true, Message = "وضعیت با موفقیت به روزرسانی شد" });
    }

    private string GetModelStateError()
    {
        var message = string.Join(" | ",
            ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.Exception?.Message : e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m)));

        return string.IsNullOrWhiteSpace(message) ? "درخواست نامعتبر است" : message!;
    }
}
