namespace Annum.Web.Services;

// Web-local copies of the API's auth DTOs (Annum.Web references Core only, not Annum.API).
// They match the JSON shape of Annum.API.Contracts.AuthRequest/AuthResponse.
public sealed record LoginRequest(string Email, string Password);

public sealed record TokenResponse(string Token, DateTime ExpiresAtUtc, Guid UserId, string Email);
