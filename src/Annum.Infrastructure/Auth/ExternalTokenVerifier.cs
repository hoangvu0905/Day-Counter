using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Annum.Core.Enums;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace Annum.Infrastructure.Auth;

/// <summary>
/// Real external token verification. Google id_tokens are validated with Google's signature
/// library; Facebook access tokens are validated via the Graph debug_token endpoint (confirming
/// the token belongs to our app) and profile is read from /me.
/// </summary>
public sealed class ExternalTokenVerifier : IExternalTokenVerifier
{
    private readonly HttpClient _http;
    private readonly ExternalAuthOptions _options;

    public ExternalTokenVerifier(HttpClient http, IOptions<ExternalAuthOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public Task<ExternalUserInfo> VerifyAsync(AuthProvider provider, string providerToken, CancellationToken cancellationToken = default)
        => provider switch
        {
            AuthProvider.Google => VerifyGoogleAsync(providerToken),
            AuthProvider.Facebook => VerifyFacebookAsync(providerToken, cancellationToken),
            _ => throw new AuthException($"Unsupported external provider '{provider}'."),
        };

    private async Task<ExternalUserInfo> VerifyGoogleAsync(string idToken)
    {
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { _options.Google.ClientId },
            };
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            return new ExternalUserInfo(AuthProvider.Google, payload.Subject, payload.Email ?? string.Empty, payload.Name);
        }
        catch (InvalidJwtException ex)
        {
            throw new AuthException($"Invalid Google token: {ex.Message}");
        }
    }

    private async Task<ExternalUserInfo> VerifyFacebookAsync(string accessToken, CancellationToken ct)
    {
        var appToken = $"{_options.Facebook.AppId}|{_options.Facebook.AppSecret}";
        var debug = await _http.GetFromJsonAsync<FacebookDebugResponse>(
            $"https://graph.facebook.com/debug_token?input_token={Uri.EscapeDataString(accessToken)}&access_token={Uri.EscapeDataString(appToken)}",
            ct);

        if (debug?.Data is null || !debug.Data.IsValid || debug.Data.AppId != _options.Facebook.AppId)
        {
            throw new AuthException("Invalid Facebook token.");
        }

        var me = await _http.GetFromJsonAsync<FacebookMeResponse>(
            $"https://graph.facebook.com/me?fields=id,name,email&access_token={Uri.EscapeDataString(accessToken)}",
            ct);

        if (me?.Id is null)
        {
            throw new AuthException("Unable to read Facebook profile.");
        }

        return new ExternalUserInfo(AuthProvider.Facebook, me.Id, me.Email ?? string.Empty, me.Name);
    }

    private sealed class FacebookDebugResponse
    {
        [JsonPropertyName("data")] public FacebookDebugData? Data { get; set; }
    }

    private sealed class FacebookDebugData
    {
        [JsonPropertyName("is_valid")] public bool IsValid { get; set; }
        [JsonPropertyName("app_id")] public string? AppId { get; set; }
    }

    private sealed class FacebookMeResponse
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("email")] public string? Email { get; set; }
    }
}
