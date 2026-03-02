using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace PaymentsAPI.API.Controllers;

/// <summary>
/// Development-only token issuance endpoint.
/// In production, tokens are issued by a dedicated Identity Provider (IdP).
/// This controller is disabled when ASPNETCORE_ENVIRONMENT != Development.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;

    public AuthController(IConfiguration config, IHostEnvironment env)
    {
        _config = config;
        _env    = env;
    }

    /// <summary>Issues a short-lived JWT for testing. Development only.</summary>
    [HttpPost("token")]
    public IActionResult GetToken([FromBody] TokenRequest request)
    {
        if (!_env.IsDevelopment())
            return NotFound(); // Silently hide in non-dev environments

        // In a real system, verify username/password against a user store.
        // Here we accept any non-empty credentials for demo purposes.
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { code = "INVALID_CREDENTIALS", message = "Username and password are required." });

        var secret    = _config["Jwt:Secret"]!;
        var issuer    = _config["Jwt:Issuer"]    ?? "payments-api";
        var audience  = _config["Jwt:Audience"]  ?? "payments-api-clients";
        var expiresIn = int.Parse(_config["Jwt:ExpiresInMinutes"] ?? "60");

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,  request.Username),
            new Claim(JwtRegisteredClaimNames.Jti,  Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier,    request.Username),
        };

        var token = new JwtSecurityToken(
            issuer:    issuer,
            audience:  audience,
            claims:    claims,
            notBefore: DateTime.UtcNow,
            expires:   DateTime.UtcNow.AddMinutes(expiresIn),
            signingCredentials: creds);

        return Ok(new
        {
            accessToken = new JwtSecurityTokenHandler().WriteToken(token),
            tokenType   = "Bearer",
            expiresIn   = expiresIn * 60
        });
    }
}

public record TokenRequest(string Username, string Password);
