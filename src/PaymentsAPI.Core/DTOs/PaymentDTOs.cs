using System.ComponentModel.DataAnnotations;

namespace PaymentsAPI.Core.DTOs;

/// <summary>Request body for creating a new payment.</summary>
public record CreatePaymentRequest
{
    /// <summary>
    /// Client-generated idempotency key. Must be unique per logical payment.
    /// Re-submitting the same key returns the original result without re-charging.
    /// </summary>
    [Required]
    [StringLength(128, MinimumLength = 8)]
    [RegularExpression(@"^[a-zA-Z0-9\-_]+$", ErrorMessage = "ReferenceId may only contain alphanumeric characters, hyphens, and underscores.")]
    public string ReferenceId { get; init; } = default!;

    /// <summary>Payment amount. Must be positive and ≤ 1,000,000.</summary>
    [Required]
    [Range(0.01, 1_000_000, ErrorMessage = "Amount must be between 0.01 and 1,000,000.")]
    public decimal Amount { get; init; }

    /// <summary>ISO 4217 currency code (e.g. USD, EUR, GBP).</summary>
    [Required]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "Currency must be a 3-letter ISO 4217 code.")]
    [RegularExpression(@"^[A-Za-z]{3}$", ErrorMessage = "Currency must contain only letters.")]
    public string Currency { get; init; } = default!;
}

/// <summary>Unified payment response envelope.</summary>
public record PaymentResponse
{
    public Guid PaymentId { get; init; }
    public string ReferenceId { get; init; } = default!;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = default!;
    public string Status { get; init; } = default!;
    public string? ProcessorTransactionId { get; init; }
    public string? FailureReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>True when a duplicate ReferenceId was supplied and the original result is returned.</summary>
    public bool IsIdempotentReplay { get; init; }
}

/// <summary>Standard error envelope returned on all non-2xx responses.</summary>
public record ErrorResponse
{
    public string Code { get; init; } = default!;
    public string Message { get; init; } = default!;
    public IDictionary<string, string[]>? ValidationErrors { get; init; }
    public string TraceId { get; init; } = default!;
}
