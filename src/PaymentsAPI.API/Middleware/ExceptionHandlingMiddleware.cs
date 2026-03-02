using System.Net;
using System.Text.Json;
using PaymentsAPI.Core.Exceptions;

namespace PaymentsAPI.API.Middleware;

/// <summary>
/// Translates domain exceptions to well-structured HTTP error responses.
/// Prevents stack traces from leaking to clients in production.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
    {
        _next   = next;
        _logger = logger;
        _env    = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var traceId = context.TraceIdentifier;

        var (statusCode, code, message) = ex switch
        {
            PaymentNotFoundException     => (HttpStatusCode.NotFound,            "PAYMENT_NOT_FOUND",    ex.Message),
            PaymentValidationException   => (HttpStatusCode.UnprocessableEntity,  "BUSINESS_RULE_VIOLATED", ex.Message),
            InvalidPaymentStateException => (HttpStatusCode.Conflict,            "INVALID_STATE",        ex.Message),
            OperationCanceledException   => (HttpStatusCode.ServiceUnavailable,  "REQUEST_CANCELLED",    "The request was cancelled."),
            _                            => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR",       "An unexpected error occurred.")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(ex, "Unhandled exception. TraceId={TraceId}", traceId);
        else
            _logger.LogWarning(ex, "Handled domain exception: {Code}. TraceId={TraceId}", code, traceId);

        var body = new
        {
            code,
            message,
            traceId,
            // Surface detail only in Development to avoid info leakage
            detail = _env.IsDevelopment() ? ex.ToString() : null
        };

        context.Response.StatusCode  = (int)statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, _jsonOpts));
    }
}
