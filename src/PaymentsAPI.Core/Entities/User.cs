namespace PaymentsAPI.Core.Entities;

/// <summary>
/// Represents a registered user.
/// Passwords are never stored in plain text — only the BCrypt hash.
/// </summary>
public class User
{
    public Guid Id { get; private set; }
    public string Username { get; private set; } = default!;
    public string Email { get; private set; } = default!;

    /// <summary>BCrypt hash of the password. Never the raw password.</summary>
    public string PasswordHash { get; private set; } = default!;

    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public static User Create(string username, string email, string passwordHash)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Username = username.Trim().ToLowerInvariant(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
