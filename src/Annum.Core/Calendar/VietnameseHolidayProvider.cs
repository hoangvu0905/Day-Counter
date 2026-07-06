using Annum.Core.Interfaces;
using Annum.Core.Models;

namespace Annum.Core.Calendar;

/// <summary>
/// Supplies holidays for a given year and culture. For "vi-*" cultures it returns Vietnamese
/// public holidays — including lunar-derived ones (Tết, Hùng Kings, Mid-Autumn) resolved to
/// their solar dates via <see cref="ILunarCalendarConverter"/>. Other cultures fall back to a
/// minimal set of fixed US federal holidays (demonstrates culture-driven holidays).
/// </summary>
public sealed class VietnameseHolidayProvider : IHolidayProvider
{
    private readonly ILunarCalendarConverter _lunar;

    public VietnameseHolidayProvider(ILunarCalendarConverter lunar) => _lunar = lunar;

    public IReadOnlyList<Holiday> GetHolidays(int year, string culture)
    {
        return IsVietnamese(culture) ? GetVietnameseHolidays(year) : GetUnitedStatesHolidays(year);
    }

    private static bool IsVietnamese(string culture)
        => !string.IsNullOrEmpty(culture) && culture.StartsWith("vi", StringComparison.OrdinalIgnoreCase);

    private List<Holiday> GetVietnameseHolidays(int year)
    {
        var holidays = new List<Holiday>
        {
            // Fixed solar holidays.
            new(new DateOnly(year, 1, 1), "Tết Dương lịch", IsLunar: false),
            new(new DateOnly(year, 4, 30), "Ngày Giải phóng miền Nam", IsLunar: false),
            new(new DateOnly(year, 5, 1), "Ngày Quốc tế Lao động", IsLunar: false),
            new(new DateOnly(year, 9, 2), "Quốc khánh", IsLunar: false),
        };

        // Lunar-derived holidays for lunar year == solar `year` (all fall within this solar year).
        holidays.Add(LunarHoliday(1, 1, year, "Tết Nguyên Đán"));   // Lunar New Year (day 1)
        holidays.Add(LunarHoliday(2, 1, year, "Tết Nguyên Đán"));   // day 2
        holidays.Add(LunarHoliday(3, 1, year, "Tết Nguyên Đán"));   // day 3
        holidays.Add(LunarHoliday(10, 3, year, "Giỗ Tổ Hùng Vương"));
        holidays.Add(LunarHoliday(15, 8, year, "Tết Trung Thu"));

        return holidays;
    }

    private Holiday LunarHoliday(int lunarDay, int lunarMonth, int lunarYear, string name)
    {
        var solar = _lunar.LunarToSolar(new LunarDate(lunarDay, lunarMonth, lunarYear, IsLeapMonth: false));
        return new Holiday(solar, name, IsLunar: true);
    }

    private static List<Holiday> GetUnitedStatesHolidays(int year) => new()
    {
        new(new DateOnly(year, 1, 1), "New Year's Day", IsLunar: false),
        new(new DateOnly(year, 7, 4), "Independence Day", IsLunar: false),
        new(new DateOnly(year, 11, 11), "Veterans Day", IsLunar: false),
        new(new DateOnly(year, 12, 25), "Christmas Day", IsLunar: false),
    };
}
