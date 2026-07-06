using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Infrastructure.Auth;
using Annum.Tests.Fakes;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Annum.Tests.Auth;

public class JwtTokenServiceTests
{
    [Fact]
    public void CreateToken_Produces_A_Validatable_Token_With_Subject_And_Email()
    {
        var options = new JwtOptions
        {
            Issuer = "annum-test",
            Audience = "annum-test",
            Key = "unit-test-signing-key-0123456789ABCDEFGHIJK",
            ExpiryMinutes = 60,
        };
        var service = new JwtTokenService(Options.Create(options), new FakeDateTimeProvider(new DateOnly(2024, 6, 1)));
        var user = new User { Id = Guid.NewGuid(), Email = "a@b.com", AuthProvider = AuthProvider.Local };

        var token = service.CreateToken(user);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)),
            ValidateLifetime = false, // token is stamped with the fake clock's time
        }, out _);

        principal.FindFirst("sub")!.Value.Should().Be(user.Id.ToString());
        principal.FindFirst("email")!.Value.Should().Be("a@b.com");
    }
}
