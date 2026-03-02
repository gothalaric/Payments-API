using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Entities;

namespace PaymentsAPI.Core.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> FindByReferenceIdAsync(string referenceId, CancellationToken ct = default);
    Task<Payment?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task UpdateAsync(Payment payment, CancellationToken ct = default);
}

public interface IPaymentService
{
    Task<(PaymentResponse Response, bool IsCreated)> ProcessPaymentAsync(
        CreatePaymentRequest request,
        string userId,
        CancellationToken ct = default);

    Task<PaymentResponse> GetPaymentAsync(Guid paymentId, CancellationToken ct = default);
}

/// <summary>Abstraction over the payment gateway/processor (simulated).</summary>
public interface IPaymentProcessor
{
    Task<ProcessorResult> ChargeAsync(Guid paymentId, decimal amount, string currency, CancellationToken ct = default);
}

public record ProcessorResult(bool Success, string TransactionId, string? ErrorMessage);
