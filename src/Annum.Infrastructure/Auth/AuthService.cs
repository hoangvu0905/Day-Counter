using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Core.Models;
using Microsoft.Extensions.Options;

namespace Annum.Infrastructure.Auth;

/// <summary>Local (email/password) and external (Google/Facebook) authentication (Part 6).</summary>
public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IExternalTokenVerifier _verifier;
    private readonly IDateTimeProvider _clock;
    private readonly JwtOptions _jwt;

    public AuthService(
        IUserRepository users,
        IUnitOfWork uow,
        IPasswordHasher hasher,
        ITokenService tokens,
        IExternalTokenVerifier verifier,
        IDateTimeProvider clock,
        IOptions<JwtOptions> jwt)
    {
        _users = users;
        _uow = uow;
        _hasher = hasher;
        _tokens = tokens;
        _verifier = verifier;
        _clock = clock;
        _jwt = jwt.Value;
    }

    public async Task<AuthResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        email = Normalize(email);
        if (await _users.GetByEmailAsync(email, cancellationToken) is not null)
        {
            throw new AuthException("An account with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = _hasher.Hash(password),
            AuthProvider = AuthProvider.Local,
            CreatedAt = _clock.UtcNow.UtcDateTime,
        };

        await _users.AddAsync(user, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        return BuildResult(user);
    }

    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        email = Normalize(email);
        var user = await _users.GetByEmailAsync(email, cancellationToken);
        if (user?.PasswordHash is null || !_hasher.Verify(password, user.PasswordHash))
        {
            throw new AuthException("Invalid email or password.");
        }

        return BuildResult(user);
    }

    public async Task<AuthResult> ExternalLoginAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default)
    {
        var info = await _verifier.VerifyAsync(provider, providerToken, cancellationToken);

        var user = await _users.GetByExternalIdAsync(provider, info.ExternalId, cancellationToken);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = info.Email,
                AuthProvider = provider,
                ExternalId = info.ExternalId,
                DisplayName = info.DisplayName,
                CreatedAt = _clock.UtcNow.UtcDateTime,
            };
            await _users.AddAsync(user, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return BuildResult(user);
    }

    private AuthResult BuildResult(User user)
    {
        var token = _tokens.CreateToken(user);
        var expires = _clock.UtcNow.UtcDateTime.AddMinutes(_jwt.ExpiryMinutes);
        return new AuthResult(token, expires, user.Id, user.Email);
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
