using Annum.Core.Models;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

public class DateBreakdownTests
{
    [Fact]
    public void ToString_AllZero_Returns_ZeroDays()
    {
        new DateBreakdown(0, 0, 0, 0).ToString().Should().Be("0 days");
    }

    [Theory]
    [InlineData(1, 4, 15, "1 year, 4 months, 15 days")]
    [InlineData(2, 3, 4, "2 years, 3 months, 4 days")]
    [InlineData(1, 1, 1, "1 year, 1 month, 1 day")]   // singular forms
    [InlineData(0, 4, 15, "4 months, 15 days")]        // zero year skipped
    [InlineData(1, 0, 0, "1 year")]                    // zero month + day skipped
    [InlineData(0, 0, 5, "5 days")]
    public void ToString_Formats_With_Correct_Pluralization_And_Skips_Zero_Parts(
        int years, int months, int days, string expected)
    {
        new DateBreakdown(years, months, days, 0).ToString().Should().Be(expected);
    }
}
