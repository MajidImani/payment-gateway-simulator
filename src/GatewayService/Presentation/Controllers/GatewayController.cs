using Microsoft.AspNetCore.Mvc;
using GatewayService.Application.Services;

namespace GatewayService.Presentation.Controllers;

[ApiController]
[Route("api/gateway")]
public class GatewayController : ControllerBase
{
    private readonly IGatewayService _gatewayService;
    private readonly ILogger<GatewayController> _logger;

    public GatewayController(IGatewayService gatewayService, ILogger<GatewayController> logger)
    {
        _gatewayService = gatewayService;
        _logger = logger;
    }

    [HttpGet("pay/{token:guid}")]
    public async Task<IActionResult> Pay(Guid token)
    {
        try
        {
            _logger.LogInformation("Payment request received for token: {Token}", token);
            var response = await _gatewayService.ProcessPaymentAsync(token);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment for token: {Token}", token);
            return StatusCode(500, new { isSuccess = false, message = "خطای سرور" });
        }
    }
}
