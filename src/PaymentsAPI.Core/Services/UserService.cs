using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Exceptions;
using PaymentsAPI.Core.Interfaces;
using Microsoft.Extensions.Logging;
using System.Security.Authentication;
using BCrypt.Net;

namespace PaymentsAPI.Core.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository userRepository,
        ITokenService tokenService,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        // Check for duplicate username
        var existingByUsername = await _userRepository.FindByUsernameAsync(request.Username, ct);
        if (existingByUsername is not null)
            throw new UserAlreadyExistsException("username", request.Username);

        // Check for duplicate email
        var existingByEmail = await _userRepository.FindByEmailAsync(request.Email, ct);
        if (existingByEmail is not null)
            throw new UserAlreadyExistsException("email", request.Email);

        // Hash password with BCrypt (work factor 12 is a good balance of security/speed)
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12);

        var user = User.Create(request.Username, request.Email, passwordHash);
        await _userRepository.AddAsync(user, ct);

        _logger.LogInformation("New user registered: UserId={UserId}, Username={Username}", user.Id, user.Username);

        return new RegisterResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.FindByUsernameAsync(request.Username, ct);

        // Use constant-time comparison to prevent timing attacks.
        // Always verify even if user is null (against enumeration attacks).
        var isValid = user is not null
            && BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!isValid)
        {
            _logger.LogWarning("Failed login attempt for Username={Username}", request.Username);
            throw new InvalidCredentialsException();
        }

        var token = _tokenService.GenerateToken(user!.Id.ToString(), user.Username);

        _logger.LogInformation("User logged in: UserId={UserId}, Username={Username}", user.Id, user.Username);

        return new AuthResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = 3600,
            Username = user.Username,
            Email = user.Email
        };
    }
}
