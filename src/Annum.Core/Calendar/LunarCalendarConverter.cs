using Annum.Core.Interfaces;
using Annum.Core.Models;

namespace Annum.Core.Calendar;

/// <summary>
/// <see cref="ILunarCalendarConverter"/> for the Vietnamese lunar calendar (time zone UTC+7).
/// Thin, stateless wrapper over <see cref="VietnameseLunarCalendar"/>.
/// </summary>
public sealed class LunarCalendarConverter : ILunarCalendarConverter
{
    /// <summary>Vietnam standard time offset in hours.</summary>
    private const double TimeZone = 7.0;

    public LunarDate SolarToLunar(DateOnly solarDate)
    {
        var (day, month, year, leap) = VietnameseLunarCalendar.ConvertSolar2Lunar(
            solarDate.Day, solarDate.Month, solarDate.Year, TimeZone);
        return new LunarDate(day, month, year, leap);
    }

    public DateOnly LunarToSolar(LunarDate lunarDate)
    {
        var (day, month, year) = VietnameseLunarCalendar.ConvertLunar2Solar(
            lunarDate.Day, lunarDate.Month, lunarDate.Year, lunarDate.IsLeapMonth, TimeZone);

        if (day == 0)
        {
            throw new ArgumentException(
                $"Lunar date {lunarDate} cannot be resolved to a solar date.", nameof(lunarDate));
        }

        return new DateOnly(year, month, day);
    }
}
