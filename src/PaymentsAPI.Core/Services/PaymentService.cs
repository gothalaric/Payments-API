using Microsoft.Extensions.Logging;
using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Enums;
using PaymentsAPI.Core.Exceptions;
using PaymentsAPI.Core.Interfaces;

namespace PaymentsAPI.Core.Services;

/// <summary>
/// Orchestrates payment creation, idempotency, validation, and processing.
/// All external I/O is injected, keeping this class independently testable.
/// </summary>
public sealed class PaymentService : IPaymentService
{
    private static readonly HashSet<string> SupportedCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD", "EUR", "GBP", "JPY", "AUD", "CAD", "CHF", "CNY", "SGD", "PHP"
    };

    private readonly IPaymentRepository _repository;
    private readonly IPaymentProcessor _processor;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IPaymentRepository repository,
        IPaymentProcessor processor,
        ILogger<PaymentService> logger)
    {
        _repository = repository;
        _processor = processor;
        _logger = logger;
    }

    /// <summary>
    /// Creates or replays a payment.
    /// Returns (response, isCreated=true) for new payments and
    /// (response, isCreated=false) when ReferenceId already exists (idempotent replay).
    /// </summary>
    public async Task<(PaymentResponse Response, bool IsCreated)> ProcessPaymentAsync(
        CreatePaymentRequest request,
        string userId,
        CancellationToken ct = default)
    {
        if (!SupportedCurrencies.Contains(request.Currency))
        {
            throw new PaymentValidationException(
                $"Currency '{request.Currency.ToUpperInvariant()}' is not supported. " +
                $"Supported currencies: {string.Join(", ", SupportedCurrencies)}.");
        }

        var existing = await _repository.FindByReferenceIdAsync(request.ReferenceId, ct);
        if (existing is not null)
        {
            _logger.LogInformation(
                "Idempotent replay for ReferenceId={ReferenceId}, PaymentId={PaymentId}, Status={Status}",
                request.ReferenceId, existing.Id, existing.Status);

            return (MapToResponse(existing, isReplay: true), IsCreated: false);
        }

      
        var payment = Payment.Create(
            referenceId: request.ReferenceId,
            amount: request.Amount,
            currency: request.Currency,
            createdByUserId: userId);

        await _repository.AddAsync(payment, ct);

        _logger.LogInformation(
            "Payment created: PaymentId={PaymentId}, ReferenceId={ReferenceId}, Amount={Amount} {Currency}",
            payment.Id, payment.ReferenceId, payment.Amount, payment.Currency);

   
        payment.MarkProcessing();
        await _repository.UpdateAsync(payment, ct);

  
        ProcessorResult result;
        try
        {
            result = await _processor.ChargeAsync(payment.Id, payment.Amount, payment.Currency, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processor threw an exception for PaymentId={PaymentId}", payment.Id);
            payment.MarkFailed("Processor communication error. Please retry.");
            await _repository.UpdateAsync(payment, ct);
            return (MapToResponse(payment, isReplay: false), IsCreated: true);
        }

        // --- Update final state ---
        if (result.Success)
        {
            payment.MarkCompleted(result.TransactionId);
            _logger.LogInformation("Payment completed: PaymentId={PaymentId}, TxId={TxId}", payment.Id, result.TransactionId);
        }
        else
        {
            payment.MarkRejected(result.ErrorMessage ?? "Payment was declined by the processor.");
            _logger.LogWarning("Payment rejected: PaymentId={PaymentId}, Reason={Reason}", payment.Id, result.ErrorMessage);
        }

        await _repository.UpdateAsync(payment, ct);
        return (MapToResponse(payment, isReplay: false), IsCreated: true);
    }

    public async Task<PaymentResponse> GetPaymentAsync(Guid paymentId, CancellationToken ct = default)
    {
        var payment = await _repository.FindByIdAsync(paymentId, ct)
            ?? throw new PaymentNotFoundException(paymentId);

        return MapToResponse(payment, isReplay: false);
    }


    private static PaymentResponse MapToResponse(Payment p, bool isReplay) => new()
    {
        PaymentId = p.Id,
        ReferenceId = p.ReferenceId,
        Amount = p.Amount,
        Currency = p.Currency,
        Status = p.Status.ToString(),
        ProcessorTransactionId = p.ProcessorTransactionId,
        FailureReason = p.FailureReason,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        IsIdempotentReplay = isReplay
    };
}
