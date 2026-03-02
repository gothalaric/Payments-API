using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Infrastructure.Data;
using PaymentsAPI.Infrastructure.Repositories;
using Xunit;

namespace PaymentsAPI.Tests.Services;

public class PaymentRepositoryTests : IDisposable
{
    private readonly PaymentsDbContext _db;
    private readonly PaymentRepository _repo;

    public PaymentRepositoryTests()
    {
        var opts = new DbContextOptionsBuilder<PaymentsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db   = new PaymentsDbContext(opts);
        _repo = new PaymentRepository(_db, NullLogger<PaymentRepository>.Instance);
    }

    [Fact]
    public async Task AddAndFindByReferenceId_ReturnsCorrectPayment()
    {
        var payment = Payment.Create("ref-test-1", 50m, "GBP", "u1");
        await _repo.AddAsync(payment);

        var found = await _repo.FindByReferenceIdAsync("ref-test-1");

        found.Should().NotBeNull();
        found!.Amount.Should().Be(50m);
        found.Currency.Should().Be("GBP");
    }

    [Fact]
    public async Task FindByReferenceId_NotFound_ReturnsNull()
    {
        var result = await _repo.FindByReferenceIdAsync("nonexistent");
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_PersistsStateChange()
    {
        var payment = Payment.Create("ref-update", 75m, "USD", "u2");
        await _repo.AddAsync(payment);

        payment.MarkProcessing();
        payment.MarkCompleted("TXN-UP-001");
        await _repo.UpdateAsync(payment);

        var updated = await _repo.FindByIdAsync(payment.Id);
        updated!.Status.ToString().Should().Be("Completed");
        updated.ProcessorTransactionId.Should().Be("TXN-UP-001");
    }

    public void Dispose() => _db.Dispose();
}
