using PaymentsAPI.Core.Enums;

namespace PaymentsAPI.Core.Entities;

/// <summary>
/// Represents a payment record in the system.
/// ReferenceId is the idempotency key — enforced unique at DB level.
/// </summary>
public class Payment
{
    public Guid Id { get; private set; }

    /// <summary>Client-supplied idempotency key. Unique per client.</summary>
    public string ReferenceId { get; private set; } = default!;

    public decimal Amount { get; private set; }

    /// <summary>ISO 4217 currency code, stored uppercase.</summary>
    public string Currency { get; private set; } = default!;

    public PaymentStatus Status { get; private set; }

    public string? FailureReason { get; private set; }

    /// <summary>Gateway or processor transaction ID (simulated here).</summary>
    public string? ProcessorTransactionId { get; private set; }

    public string CreatedByUserId { get; private set; } = default!;

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    // EF Core needs a parameterless constructor
    private Payment() { }

    public static Payment Create(
        string referenceId,
        decimal amount,
        string currency,
        string createdByUserId)
    {
        return new Payment
        {
            Id = Guid.NewGuid(),
            ReferenceId = referenceId,
            Amount = amount,
            Currency = currency.ToUpperInvariant(),
            Status = PaymentStatus.Pending,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkProcessing()
    {
        Status = PaymentStatus.Processing;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkCompleted(string processorTransactionId)
    {
        Status = PaymentStatus.Completed;
        ProcessorTransactionId = processorTransactionId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string reason)
    {
        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkRejected(string reason)
    {
        Status = PaymentStatus.Rejected;
        FailureReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
