using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Models;

namespace Annum.Core.Interfaces;

/// <summary>Authentication for local and external (Google/Facebook) providers (Part 6).</summary>
public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    /// <summary>Verifies a provider token (Google id_token / Facebook access token) and issues an app token.</summary>
    Task<AuthResult> ExternalLoginAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default);
}

/// <summary>Issues signed application tokens (JWT) for authenticated users (Part 6).</summary>
public interface ITokenService
{
    string CreateToken(User user);
}

/// <summary>Hashes and verifies local-account passwords (Part 6).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
