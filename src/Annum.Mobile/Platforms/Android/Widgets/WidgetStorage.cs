using System.Text.Json;
using Android.Content;
using Annum.Core.Entities;

namespace Annum.Mobile.Widgets;

/// <summary>
/// The app writes a JSON snapshot of the current counters here whenever data changes; widgets
/// read it (they run without the app's DI container, so they don't touch EF directly).
/// </summary>
public static class WidgetSnapshotStore
{
    private const string FileName = "annum_widget.json";

    public static void Save(IEnumerable<DayCounterItem> counters)
    {
        try
        {
            var context = Android.App.Application.Context;
            var path = Path.Combine(context.FilesDir!.AbsolutePath, FileName);
            File.WriteAllText(path, JsonSerializer.Serialize(counters.ToList()));
        }
        catch
        {
            // Widget snapshots are best-effort; never let a widget refresh crash the app.
        }
    }

    public static List<DayCounterItem> Load(Context context)
    {
        try
        {
            var path = Path.Combine(context.FilesDir!.AbsolutePath, FileName);
            if (!File.Exists(path))
            {
                return new List<DayCounterItem>();
            }
            return JsonSerializer.Deserialize<List<DayCounterItem>>(File.ReadAllText(path)) ?? new List<DayCounterItem>();
        }
        catch
        {
            return new List<DayCounterItem>();
        }
    }
}

/// <summary>Per-widget configuration (which counter, which large template) in SharedPreferences.</summary>
public static class WidgetConfigStore
{
    private const string Prefs = "annum_widgets";

    public static void SetCounter(Context context, int widgetId, Guid counterId, string template)
    {
        var editor = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.Edit()!;
        editor.PutString($"w{widgetId}_counter", counterId.ToString());
        editor.PutString($"w{widgetId}_template", template);
        editor.Apply();
    }

    public static void Clear(Context context, int widgetId)
    {
        var editor = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.Edit()!;
        editor.Remove($"w{widgetId}_counter");
        editor.Remove($"w{widgetId}_template");
        editor.Apply();
    }

    public static Guid? GetCounter(Context context, int widgetId)
    {
        var value = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.GetString($"w{widgetId}_counter", null);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    public static string GetTemplate(Context context, int widgetId)
        => context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.GetString($"w{widgetId}_template", "A") ?? "A";
}
