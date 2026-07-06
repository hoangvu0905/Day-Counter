using Annum.Infrastructure.Auth;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Auth;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_Then_Verify_Succeeds()
    {
        var hash = _hasher.Hash("correct horse battery staple");

        _hasher.Verify("correct horse battery staple", hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_Wrong_Password_Fails()
    {
        var hash = _hasher.Hash("password1");

        _hasher.Verify("password2", hash).Should().BeFalse();
    }

    [Fact]
    public void Hash_Is_Salted_So_Two_Hashes_Of_Same_Password_Differ()
    {
        _hasher.Hash("same").Should().NotBe(_hasher.Hash("same"));
    }

    [Fact]
    public void Verify_Malformed_Hash_Returns_False()
    {
        _hasher.Verify("anything", "not-a-valid-hash").Should().BeFalse();
    }
}
