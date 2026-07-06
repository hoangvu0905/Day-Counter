using Annum.Core.Enums;
using Annum.Core.Models;

namespace Annum.Web.Services;

/// <summary>
/// Lightweight in-memory localization (en-US / vi-VN). We use dictionaries rather than .resx +
/// satellite assemblies to keep the WASM build simple and deterministic; the UI localizes the
/// numeric results from Core (which are culture-neutral) here.
/// </summary>
public sealed class LocalizationService
{
    public string Language { get; private set; } = "vi-VN";

    public event Action? OnChange;

    public void SetLanguage(string language)
    {
        Language = language;
        OnChange?.Invoke();
    }

    private bool Vi => Language == "vi-VN";

    public string this[string key] =>
        Strings.TryGetValue(Language, out var table) && table.TryGetValue(key, out var value) ? value : key;

    public string CountText(CountResult result) => result.Direction switch
    {
        CountDirection.Passed => Vi ? $"{result.TotalDays} ngày đã trôi qua" : $"{result.TotalDays} day{Plural(result.TotalDays)} passed",
        CountDirection.Remaining => Vi ? $"còn {result.TotalDays} ngày" : $"{result.TotalDays} day{Plural(result.TotalDays)} left",
        _ => Vi ? "Hôm nay" : "Today",
    };

    public string BreakdownText(DateBreakdown b)
    {
        var parts = new List<string>(3);
        if (b.Years > 0) parts.Add(Vi ? $"{b.Years} năm" : $"{b.Years} year{Plural(b.Years)}");
        if (b.Months > 0) parts.Add(Vi ? $"{b.Months} tháng" : $"{b.Months} month{Plural(b.Months)}");
        if (b.Days > 0) parts.Add(Vi ? $"{b.Days} ngày" : $"{b.Days} day{Plural(b.Days)}");
        if (parts.Count == 0) return Vi ? "0 ngày" : "0 days";
        return string.Join(", ", parts);
    }

    public string MonthName(int month) => (Vi ? MonthsVi : MonthsEn)[month - 1];

    public string WeekdayShort(DayOfWeek day) => (Vi ? WeekdaysVi : WeekdaysEn)[(int)day];

    /// <summary>Weekday order for the calendar header, starting from <paramref name="start"/>.</summary>
    public IReadOnlyList<DayOfWeek> OrderedWeekdays(DayOfWeek start)
    {
        var days = new DayOfWeek[7];
        for (int i = 0; i < 7; i++)
        {
            days[i] = (DayOfWeek)(((int)start + i) % 7);
        }
        return days;
    }

    private static string Plural(int n) => n == 1 ? string.Empty : "s";

    private static readonly string[] MonthsEn =
        { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

    private static readonly string[] MonthsVi =
        { "Tháng 1", "Tháng 2", "Tháng 3", "Tháng 4", "Tháng 5", "Tháng 6", "Tháng 7", "Tháng 8", "Tháng 9", "Tháng 10", "Tháng 11", "Tháng 12" };

    // Indexed by DayOfWeek (0 = Sunday).
    private static readonly string[] WeekdaysEn = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    private static readonly string[] WeekdaysVi = { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };

    private static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
    {
        ["en-US"] = new()
        {
            ["AppName"] = "Annum — Day Counter",
            ["TotalDays"] = "Total Days",
            ["Breakdown"] = "Breakdown",
            ["Counters"] = "Counters",
            ["Calendar"] = "Calendar",
            ["Login"] = "Sign in",
            ["Logout"] = "Sign out",
            ["NoPrimaryTitle"] = "No primary counter yet",
            ["NoPrimaryHint"] = "Create a counter to see your headline count here.",
            ["Add"] = "Add counter",
            ["Edit"] = "Edit",
            ["Delete"] = "Delete",
            ["Save"] = "Save",
            ["Cancel"] = "Cancel",
            ["FieldTitle"] = "Title",
            ["TargetDate"] = "Target date",
            ["Color"] = "Color",
            ["Primary"] = "Primary",
            ["MakePrimary"] = "Make primary",
            ["HideFromCalendar"] = "Hidden from calendar",
            ["Countdown"] = "Count down before target",
            ["StopOnEncounter"] = "Stop on encounter",
            ["IncludeCurrentDay"] = "Include current day",
            ["Sync"] = "Sync now",
            ["Email"] = "Email",
            ["Password"] = "Password",
            ["Register"] = "Create account",
            ["SignedInAs"] = "Signed in as",
            ["Anonymous"] = "Working offline (anonymous)",
            ["Language"] = "Language",
            ["StartOfWeek"] = "Start of week",
            ["Synced"] = "Synced with the server.",
            ["EmptyCounters"] = "No counters yet. Add your first one below.",
        },
        ["vi-VN"] = new()
        {
            ["AppName"] = "Annum — Đếm Ngày",
            ["TotalDays"] = "Tổng số ngày",
            ["Breakdown"] = "Chi tiết",
            ["Counters"] = "Bộ đếm",
            ["Calendar"] = "Lịch",
            ["Login"] = "Đăng nhập",
            ["Logout"] = "Đăng xuất",
            ["NoPrimaryTitle"] = "Chưa có bộ đếm chính",
            ["NoPrimaryHint"] = "Tạo một bộ đếm để xem số ngày nổi bật ở đây.",
            ["Add"] = "Thêm bộ đếm",
            ["Edit"] = "Sửa",
            ["Delete"] = "Xóa",
            ["Save"] = "Lưu",
            ["Cancel"] = "Hủy",
            ["FieldTitle"] = "Tiêu đề",
            ["TargetDate"] = "Ngày mục tiêu",
            ["Color"] = "Màu",
            ["Primary"] = "Chính",
            ["MakePrimary"] = "Đặt làm chính",
            ["HideFromCalendar"] = "Ẩn khỏi lịch",
            ["Countdown"] = "Đếm ngược trước ngày mục tiêu",
            ["StopOnEncounter"] = "Dừng khi gặp bộ đếm khác",
            ["IncludeCurrentDay"] = "Tính cả ngày hiện tại",
            ["Sync"] = "Đồng bộ",
            ["Email"] = "Email",
            ["Password"] = "Mật khẩu",
            ["Register"] = "Tạo tài khoản",
            ["SignedInAs"] = "Đăng nhập với",
            ["Anonymous"] = "Đang dùng ngoại tuyến (ẩn danh)",
            ["Language"] = "Ngôn ngữ",
            ["StartOfWeek"] = "Ngày đầu tuần",
            ["Synced"] = "Đã đồng bộ với máy chủ.",
            ["EmptyCounters"] = "Chưa có bộ đếm. Thêm bộ đếm đầu tiên bên dưới.",
        },
    };
}
