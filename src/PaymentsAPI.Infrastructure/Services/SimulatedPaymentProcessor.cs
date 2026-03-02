using Microsoft.Extensions.Logging;
using PaymentsAPI.Core.Interfaces;

namespace PaymentsAPI.Infrastructure.Services;

/// <summary>
/// Simulated payment processor.
/// In production, replace with a real gateway client (Stripe, Adyen, etc.).
/// Injects realistic rejection scenarios to demonstrate state handling.
/// </summary>
public sealed class SimulatedPaymentProcessor : IPaymentProcessor
{
    // Magic amounts for testing specific scenarios
    private const decimal RejectThreshold = 9999.00m;
    private const decimal FailThreshold   = 8888.00m;

    private readonly ILogger<SimulatedPaymentProcessor> _logger;

    public SimulatedPaymentProcessor(ILogger<SimulatedPaymentProcessor> logger)
        => _logger = logger;

    public async Task<ProcessorResult> ChargeAsync(
        Guid paymentId,
        decimal amount,
        string currency,
        CancellationToken ct = default)
    {

        await Task.Delay(TimeSpan.FromMilliseconds(150), ct);

        _logger.LogDebug("Processor called: PaymentId={PaymentId}, Amount={Amount} {Currency}", paymentId, amount, currency);

        if (amount == FailThreshold)
        {

            _logger.LogWarning("Simulated processor technical failure for PaymentId={PaymentId}", paymentId);
            return new ProcessorResult(false, string.Empty, "Processor temporarily unavailable.");
        }

        if (amount >= RejectThreshold)
        {

            _logger.LogWarning("Simulated processor rejection for PaymentId={PaymentId}, Amount={Amount}", paymentId, amount);
            return new ProcessorResult(false, string.Empty, "Transaction declined: exceeds single-transaction limit.");
        }


        var transactionId = $"TXN-{Guid.NewGuid():N}".ToUpperInvariant();
        return new ProcessorResult(true, transactionId, null);
    }
}
