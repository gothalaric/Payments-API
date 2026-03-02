using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Interfaces;
using PaymentsAPI.Infrastructure.Data;

namespace PaymentsAPI.Infrastructure.Repositories;

/// <summary>
/// EF Core–backed payment repository.
/// The unique index on ReferenceId provides the hard idempotency guard;
/// the service layer's pre-check provides a fast-path and better error messages.
/// </summary>
public sealed class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _db;
    private readonly ILogger<PaymentRepository> _logger;

    public PaymentRepository(PaymentsDbContext db, ILogger<PaymentRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task<Payment?> FindByReferenceIdAsync(string referenceId, CancellationToken ct = default)
        => _db.Payments
              .AsNoTracking()
              .FirstOrDefaultAsync(p => p.ReferenceId == referenceId, ct);

    public Task<Payment?> FindByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Payments
              .AsNoTracking()
              .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task AddAsync(Payment payment, CancellationToken ct = default)
    {
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Payment payment, CancellationToken ct = default)
    {
        _db.Payments.Update(payment);
        await _db.SaveChangesAsync(ct);
    }
}
