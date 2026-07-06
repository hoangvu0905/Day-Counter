using Annum.Core.Enums;

namespace Annum.Infrastructure.Auth;

/// <summary>Identity extracted from a verified external provider token.</summary>
public sealed record ExternalUserInfo(AuthProvider Provider, string ExternalId, string Email, string? DisplayName);

/// <summary>
/// Verifies a provider token (Google id_token / Facebook access token) and returns the identity.
/// Abstracted so <see cref="AuthService"/> can be tested with a fake (no network required).
/// </summary>
public interface IExternalTokenVerifier
{
    Task<ExternalUserInfo> VerifyAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default);
}
