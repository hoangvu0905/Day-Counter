using Annum.Core.Calendar;
using Annum.Core.Models;
using FluentAssertions;
using Xunit;

namespace Annum.Tests.Core;

public class LunarCalendarTests
{
    private readonly LunarCalendarConverter _converter = new();

    [Theory]
    [InlineData(2024, 2, 10)] // Tết 2024 (Year of the Dragon)
    [InlineData(2025, 1, 29)] // Tết 2025 (Year of the Snake)
    public void Tet_Resolves_To_Known_Solar_Date(int lunarYear, int expectedMonth, int expectedDay)
    {
        var solar = _converter.LunarToSolar(new LunarDate(1, 1, lunarYear, IsLeapMonth: false));

        solar.Should().Be(new DateOnly(lunarYear, expectedMonth, expectedDay));
    }

    [Fact]
    public void Tet_2024_SolarToLunar_Is_First_Of_First_Month()
    {
        var lunar = _converter.SolarToLunar(new DateOnly(2024, 2, 10));

        lunar.Day.Should().Be(1);
        lunar.Month.Should().Be(1);
        lunar.Year.Should().Be(2024);
        lunar.IsLeapMonth.Should().BeFalse();
    }

    [Fact]
    public void SolarToLunar_Then_LunarToSolar_Is_Stable_Across_A_Full_Year()
    {
        // Round-trip every day of 2024 (a year that contains no lunar leap month but spans
        // the Tết boundary) and confirm the conversion is a true inverse.
        var date = new DateOnly(2024, 1, 1);
        var end = new DateOnly(2024, 12, 31);

        while (date <= end)
        {
            var lunar = _converter.SolarToLunar(date);
            var roundTrip = _converter.LunarToSolar(lunar);

            roundTrip.Should().Be(date, "round-trip must be stable for {0}", date);
            date = date.AddDays(1);
        }
    }

    [Fact]
    public void SolarToLunar_Detects_A_Leap_Month_In_2025()
    {
        // Lunar year 2025 (Ất Tỵ) has a leap 6th month; some day in mid-2025 must be flagged leap.
        var date = new DateOnly(2025, 1, 1);
        var end = new DateOnly(2025, 12, 31);
        var sawLeap = false;

        while (date <= end)
        {
            if (_converter.SolarToLunar(date).IsLeapMonth)
            {
                sawLeap = true;
                break;
            }
            date = date.AddDays(1);
        }

        sawLeap.Should().BeTrue();
    }
}

public class VietnameseHolidayProviderTests
{
    private readonly VietnameseHolidayProvider _provider = new(new LunarCalendarConverter());

    [Fact]
    public void Vietnamese_Holidays_Include_Fixed_And_Lunar_Dates()
    {
        var holidays = _provider.GetHolidays(2024, "vi-VN");

        holidays.Should().Contain(h => h.Date == new DateOnly(2024, 9, 2) && !h.IsLunar);          // National Day
        holidays.Should().Contain(h => h.Date == new DateOnly(2024, 2, 10) && h.IsLunar);          // Tết day 1
        holidays.Should().Contain(h => h.Date == new DateOnly(2024, 9, 17) && h.IsLunar);          // Mid-Autumn 2024
        holidays.Should().Contain(h => h.Date == new DateOnly(2024, 4, 18) && h.IsLunar);          // Hùng Kings 2024
    }

    [Fact]
    public void Culture_Switch_Changes_The_Holiday_Set()
    {
        var us = _provider.GetHolidays(2024, "en-US");

        us.Should().Contain(h => h.Date == new DateOnly(2024, 7, 4));
        us.Should().NotContain(h => h.Name == "Quốc khánh");
    }
}
