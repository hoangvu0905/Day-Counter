namespace Annum.Infrastructure.Auth;

/// <summary>
/// Raised when authentication fails: bad credentials, duplicate email on register, or an
/// invalid external provider token. Mapped to an HTTP status by the API layer.
/// </summary>
public sealed class AuthException : Exception
{
    public AuthException(string message) : base(message)
    {
    }
}
