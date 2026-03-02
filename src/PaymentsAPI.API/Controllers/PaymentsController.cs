using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Interfaces;
using System.Security.Claims;

namespace PaymentsAPI.API.Controllers;

/// <summary>
/// Payments resource — all endpoints require a valid JWT.
/// </summary>
[ApiController]
[Route("api/v1/payments")]
[Authorize]
[Produces("application/json")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IPaymentService paymentService, ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _logger         = logger;
    }

    /// <summary>
    /// Initiates a payment. Idempotent: re-submitting the same ReferenceId returns
    /// the original result without creating a duplicate charge.
    /// </summary>
    /// <response code="201">Payment created and processed.</response>
    /// <response code="200">Idempotent replay — original payment returned.</response>
    /// <response code="400">Request failed model validation.</response>
    /// <response code="401">Missing or invalid JWT token.</response>
    /// <response code="422">Business rule violated (unsupported currency, etc.).</response>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreatePayment(
        [FromBody] CreatePaymentRequest request,
        CancellationToken ct)
    {
        var userId = GetUserId();

        _logger.LogInformation(
            "CreatePayment called by UserId={UserId}, ReferenceId={ReferenceId}",
            userId, request.ReferenceId);

        var (response, isCreated) = await _paymentService.ProcessPaymentAsync(request, userId, ct);

        if (isCreated)
            return CreatedAtAction(nameof(GetPayment), new { paymentId = response.PaymentId }, response);

        // 200 for idempotent replays so callers can distinguish from new payments
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a payment by its internal ID.
    /// </summary>
    /// <response code="200">Payment found.</response>
    /// <response code="401">Missing or invalid JWT token.</response>
    /// <response code="404">Payment not found.</response>
    [HttpGet("{paymentId:guid}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPayment(Guid paymentId, CancellationToken ct)
    {
        var response = await _paymentService.GetPaymentAsync(paymentId, ct);
        return Ok(response);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Extracts the authenticated user's ID from the JWT claims.
    /// The 'sub' claim is the standard subject identifier; fall back to NameIdentifier.
    /// </summary>
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new InvalidOperationException("Authenticated user has no subject claim.");
    }
}
