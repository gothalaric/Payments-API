using System.ComponentModel.DataAnnotations;

namespace PaymentsAPI.Core.DTOs;

public record RegisterRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username may only contain letters, numbers, and underscores.")]
    public string Username { get; init; } = default!;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = default!;

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; init; } = default!;
}

public record LoginRequest
{
    [Required]
    public string Username { get; init; } = default!;

    [Required]
    public string Password { get; init; } = default!;
}

public record AuthResponse
{
    public string AccessToken { get; init; } = default!;
    public string TokenType { get; init; } = "Bearer";
    public int ExpiresIn { get; init; }
    public string Username { get; init; } = default!;
    public string Email { get; init; } = default!;
}

public record RegisterResponse
{
    public Guid UserId { get; init; }
    public string Username { get; init; } = default!;
    public string Email { get; init; } = default!;
    public DateTimeOffset CreatedAt { get; init; }
}
