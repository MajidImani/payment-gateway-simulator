using Shared.Models;
using System.Net;

namespace PaymentService.Presentation.Middleware;

/// <summary>
/// Presentation Layer: Exception Handling Middleware
/// Global exception handler for all unhandled exceptions
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception has occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = HttpStatusCode.InternalServerError.GetHashCode();

        var response = new ApiResponse
        {
            IsSuccess = false,
            Message = "خطای سرور: لطفا بعدا سعی کنید"
        };

        return context.Response.WriteAsJsonAsync(response);
    }
}
