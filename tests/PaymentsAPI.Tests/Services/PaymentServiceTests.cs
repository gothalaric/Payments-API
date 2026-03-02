using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Exceptions;
using PaymentsAPI.Core.Interfaces;
using PaymentsAPI.Core.Services;
using Xunit;

namespace PaymentsAPI.Tests.Services;

public class PaymentServiceTests
{
    // ─── Fixtures ─────────────────────────────────────────────────────────────

    private readonly Mock<IPaymentRepository> _repoMock = new();
    private readonly Mock<IPaymentProcessor>  _processorMock = new();
    private readonly PaymentService _sut;

    public PaymentServiceTests()
    {
        _sut = new PaymentService(
            _repoMock.Object,
            _processorMock.Object,
            NullLogger<PaymentService>.Instance);
    }

    private static CreatePaymentRequest ValidRequest(string? refId = null) => new()
    {
        ReferenceId = refId ?? $"ref-{Guid.NewGuid():N}",
        Amount      = 100.00m,
        Currency    = "USD"
    };

    // ─── Happy Path ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ProcessPayment_NewPayment_ReturnsCreatedAndCompleted()
    {
        // Arrange
        _repoMock.Setup(r => r.FindByReferenceIdAsync(It.IsAny<string>(), default))
                 .ReturnsAsync((Payment?)null);

        _processorMock.Setup(p => p.ChargeAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), default))
                      .ReturnsAsync(new ProcessorResult(true, "TXN-ABCDE", null));

        // Act
        var (response, isCreated) = await _sut.ProcessPaymentAsync(ValidRequest(), "user-1");

        // Assert
        isCreated.Should().BeTrue();
        response.Status.Should().Be("Completed");
        response.IsIdempotentReplay.Should().BeFalse();
        response.ProcessorTransactionId.Should().Be("TXN-ABCDE");
    }

    // ─── Idempotency ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ProcessPayment_DuplicateReferenceId_ReturnsOriginalWithoutRecharging()
    {
        // Arrange — existing completed payment in the store
        var existingPayment = Payment.Create("ref-existing", 100m, "USD", "user-1");
        existingPayment.MarkProcessing();
        existingPayment.MarkCompleted("TXN-ORIGINAL");

        _repoMock.Setup(r => r.FindByReferenceIdAsync("ref-existing", default))
                 .ReturnsAsync(existingPayment);

        // Act
        var request = new CreatePaymentRequest { ReferenceId = "ref-existing", Amount = 100m, Currency = "USD" };
        var (response, isCreated) = await _sut.ProcessPaymentAsync(request, "user-1");

        // Assert
        isCreated.Should().BeFalse();
        response.IsIdempotentReplay.Should().BeTrue();
        response.ProcessorTransactionId.Should().Be("TXN-ORIGINAL");

        // Processor must NOT be called on a replay
        _processorMock.Verify(p => p.ChargeAsync(
            It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), default), Times.Never);
    }

    // ─── Validation ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ProcessPayment_UnsupportedCurrency_ThrowsValidationException()
    {
        _repoMock.Setup(r => r.FindByReferenceIdAsync(It.IsAny<string>(), default))
                 .ReturnsAsync((Payment?)null);

        var request = new CreatePaymentRequest { ReferenceId = "ref-1", Amount = 50m, Currency = "XYZ" };

        await _sut.Invoking(s => s.ProcessPaymentAsync(request, "user-1"))
                  .Should().ThrowAsync<PaymentValidationException>()
                  .WithMessage("*XYZ*");
    }

    // ─── Processor Rejection ─────────────────────────────────────────────────

    [Fact]
    public async Task ProcessPayment_ProcessorRejects_ReturnsRejectedStatus()
    {
        _repoMock.Setup(r => r.FindByReferenceIdAsync(It.IsAny<string>(), default))
                 .ReturnsAsync((Payment?)null);

        _processorMock.Setup(p => p.ChargeAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), default))
                      .ReturnsAsync(new ProcessorResult(false, string.Empty, "Card declined."));

        var (response, isCreated) = await _sut.ProcessPaymentAsync(ValidRequest(), "user-1");

        isCreated.Should().BeTrue();
        response.Status.Should().Be("Rejected");
        response.FailureReason.Should().Be("Card declined.");
    }

    // ─── Processor Exception ─────────────────────────────────────────────────

    [Fact]
    public async Task ProcessPayment_ProcessorThrows_ReturnsFailedStatus()
    {
        _repoMock.Setup(r => r.FindByReferenceIdAsync(It.IsAny<string>(), default))
                 .ReturnsAsync((Payment?)null);

        _processorMock.Setup(p => p.ChargeAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), default))
                      .ThrowsAsync(new HttpRequestException("Gateway timeout"));

        var (response, isCreated) = await _sut.ProcessPaymentAsync(ValidRequest(), "user-1");

        isCreated.Should().BeTrue();
        response.Status.Should().Be("Failed");
        response.FailureReason.Should().Contain("Processor communication error");
    }

    // ─── GetPayment ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetPayment_NotFound_ThrowsPaymentNotFoundException()
    {
        _repoMock.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), default))
                 .ReturnsAsync((Payment?)null);

        await _sut.Invoking(s => s.GetPaymentAsync(Guid.NewGuid()))
                  .Should().ThrowAsync<PaymentNotFoundException>();
    }

    [Fact]
    public async Task GetPayment_Found_ReturnsCorrectResponse()
    {
        var payment = Payment.Create("ref-lookup", 200m, "EUR", "user-2");
        payment.MarkProcessing();
        payment.MarkCompleted("TXN-LOOKUP");

        _repoMock.Setup(r => r.FindByIdAsync(payment.Id, default))
                 .ReturnsAsync(payment);

        var response = await _sut.GetPaymentAsync(payment.Id);

        response.PaymentId.Should().Be(payment.Id);
        response.Currency.Should().Be("EUR");
        response.Status.Should().Be("Completed");
    }
}
