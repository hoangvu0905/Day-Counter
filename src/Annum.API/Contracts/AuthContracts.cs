using Annum.Core.Enums;

namespace Annum.API.Contracts;

public sealed record AuthRequest(string Email, string Password);

public sealed record ExternalAuthRequest(AuthProvider Provider, string Token);

public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, Guid UserId, string Email);
