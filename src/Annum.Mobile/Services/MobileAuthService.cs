using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Annum.Core.Interfaces;
using Microsoft.Maui.Storage;

namespace Annum.Mobile.Services;

/// <summary>Client auth for the mobile app: register/login against the API, persist the JWT, sync on sign-in.</summary>
public sealed class MobileAuthService
{
    private const string TokenKey = "annum.token";
    private const string UserIdKey = "annum.userid";
    private const string EmailKey = "annum.email";

    private readonly HttpClient _http;
    private readonly ISyncService _sync;

    public MobileAuthService(HttpClient http, ISyncService sync)
    {
        _http = http;
        _sync = sync;
        RestoreSession();
    }

    public Guid? UserId { get; private set; }
    public string? Email { get; private set; }
    public bool IsAuthenticated => UserId is not null;

    public event Action? AuthChanged;

    private void RestoreSession()
    {
        var token = Preferences.Get(TokenKey, string.Empty);
        if (!string.IsNullOrEmpty(token) && Guid.TryParse(Preferences.Get(UserIdKey, string.Empty), out var id))
        {
            UserId = id;
            Email = Preferences.Get(EmailKey, string.Empty);
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
        => AuthenticateAsync("api/auth/login", email, password, ct);

    public Task<bool> RegisterAsync(string email, string password, CancellationToken ct = default)
        => AuthenticateAsync("api/auth/register", email, password, ct);

    public void Logout()
    {
        Preferences.Remove(TokenKey);
        Preferences.Remove(UserIdKey);
        Preferences.Remove(EmailKey);
        UserId = null;
        Email = null;
        _http.DefaultRequestHeaders.Authorization = null;
        AuthChanged?.Invoke();
    }

    private async Task<bool> AuthenticateAsync(string endpoint, string email, string password, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync(endpoint, new LoginRequest(email, password), ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
        {
            return false;
        }
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);
        if (token is null)
        {
            return false;
        }

        Preferences.Set(TokenKey, token.Token);
        Preferences.Set(UserIdKey, token.UserId.ToString());
        Preferences.Set(EmailKey, token.Email);
        UserId = token.UserId;
        Email = token.Email;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        // Push local anonymous data up and pull the authoritative snapshot.
        await _sync.SyncAsync(token.UserId, ct);
        AuthChanged?.Invoke();
        return true;
    }
}
