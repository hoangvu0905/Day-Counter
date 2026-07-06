namespace Annum.Infrastructure.Auth;

/// <summary>External OAuth provider configuration, bound from the "Auth" configuration section.</summary>
public sealed class ExternalAuthOptions
{
    public GoogleOptions Google { get; set; } = new();
    public FacebookOptions Facebook { get; set; } = new();

    public sealed class GoogleOptions
    {
        public string ClientId { get; set; } = string.Empty;
    }

    public sealed class FacebookOptions
    {
        public string AppId { get; set; } = string.Empty;
        public string AppSecret { get; set; } = string.Empty;
    }
}
