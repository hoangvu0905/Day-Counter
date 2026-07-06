using Annum.Core.Common;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

public class ColorHexTests
{
    [Theory]
    [InlineData("#3B82F6")]
    [InlineData("#000000")]
    [InlineData("#ffffff")]
    public void IsValid_Accepts_Well_Formed_Colors(string value)
    {
        ColorHex.IsValid(value).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("3B82F6")]    // missing '#'
    [InlineData("#FFF")]       // shorthand not supported
    [InlineData("#GGGGGG")]    // non-hex digits
    [InlineData("#3B82F6 ")]   // trailing space
    public void IsValid_Rejects_Malformed_Colors(string? value)
    {
        ColorHex.IsValid(value).Should().BeFalse();
    }

    [Fact]
    public void Normalize_Upper_Cases_Valid_Color()
    {
        ColorHex.Normalize("#3b82f6").Should().Be("#3B82F6");
    }

    [Fact]
    public void Normalize_Throws_On_Invalid_Color()
    {
        var act = () => ColorHex.Normalize("nope");
        act.Should().Throw<ArgumentException>();
    }
}
