using Microsoft.EntityFrameworkCore;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Interfaces;
using PaymentsAPI.Infrastructure.Data;

namespace PaymentsAPI.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly PaymentsDbContext _db;

    public UserRepository(PaymentsDbContext db) => _db = db;

    public Task<User?> FindByUsernameAsync(string username, CancellationToken ct = default)
        => _db.Users
              .AsNoTracking()
              .FirstOrDefaultAsync(u => u.Username == username.ToLowerInvariant(), ct);

    public Task<User?> FindByEmailAsync(string email, CancellationToken ct = default)
        => _db.Users
              .AsNoTracking()
              .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
    }
}
