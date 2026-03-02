using Microsoft.AspNetCore.Mvc;
using PaymentsAPI.Core.DTOs;
using PaymentsAPI.Core.Interfaces;

namespace PaymentsAPI.API.Controllers;

/// <summary>
/// User registration and authentication.
/// These endpoints are intentionally public (no [Authorize]).
/// </summary>
[ApiController]
[Route("api/v1/users")]
[Produces("application/json")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
        => _userService = userService;

    /// <summary>
    /// Register a new user account.
    /// </summary>
    /// <response code="201">User created successfully.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="409">Username or email already exists.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var response = await _userService.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Register), new { userId = response.UserId }, response);
    }

    /// <summary>
    /// Login and receive a JWT access token.
    /// </summary>
    /// <response code="200">Login successful, token returned.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Invalid username or password.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var response = await _userService.LoginAsync(request, ct);
        return Ok(response);
    }
}
