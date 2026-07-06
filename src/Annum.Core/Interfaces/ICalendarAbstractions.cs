using Annum.Core.Models;

namespace Annum.Core.Interfaces;

/// <summary>Converts between solar (Gregorian) and Vietnamese lunar dates (Part 2).</summary>
public interface ILunarCalendarConverter
{
    LunarDate SolarToLunar(DateOnly solarDate);
    DateOnly LunarToSolar(LunarDate lunarDate);
}

/// <summary>Supplies holidays for a given year and culture (Part 2).</summary>
public interface IHolidayProvider
{
    /// <summary>Holidays resolved to solar dates for <paramref name="year"/> and <paramref name="culture"/> (e.g. "vi-VN").</summary>
    IReadOnlyList<Holiday> GetHolidays(int year, string culture);
}
