using System.Security.Claims;

namespace Annum.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Reads the authenticated user id from the "sub" claim (falls back to NameIdentifier).</summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(subject, out var id)
            ? id
            : throw new InvalidOperationException("The token does not contain a valid subject claim.");
    }
}
