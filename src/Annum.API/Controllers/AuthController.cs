using Annum.API.Contracts;
using Annum.Core.Interfaces;
using Annum.Core.Models;
using Annum.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Annum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(AuthRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

        try
        {
            var result = await _auth.RegisterAsync(request.Email, request.Password, cancellationToken);
            return Ok(ToResponse(result));
        }
        catch (AuthException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(AuthRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _auth.LoginAsync(request.Email, request.Password, cancellationToken);
            return Ok(ToResponse(result));
        }
        catch (AuthException)
        {
            return Unauthorized();
        }
    }

    [HttpPost("external")]
    public async Task<ActionResult<AuthResponse>> External(ExternalAuthRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _auth.ExternalLoginAsync(request.Provider, request.Token, cancellationToken);
            return Ok(ToResponse(result));
        }
        catch (AuthException)
        {
            return Unauthorized();
        }
    }

    private static AuthResponse ToResponse(AuthResult result)
        => new(result.Token, result.ExpiresAtUtc, result.UserId, result.Email);
}
