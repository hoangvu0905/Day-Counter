using Android.App;
using Android.Appwidget;
using Android.Content;
using Annum.Core.Entities;
using Annum.Core.Models;
using Annum.Core.Services;
using Annum.Infrastructure.Time;

namespace Annum.Mobile.Widgets;

/// <summary>Shared helpers for rendering widgets: resolving the counter and computing the count.</summary>
internal static class WidgetRenderer
{
    // Core counting is pure; a plain clock is all it needs (no DI container in widget context).
    private static readonly DayCountingService Counting = new(new DateTimeProvider());

    public static DayCounterItem? ResolveCounter(Context context, int widgetId)
    {
        var counters = WidgetSnapshotStore.Load(context);
        if (WidgetConfigStore.GetCounter(context, widgetId) is { } configuredId)
        {
            var match = counters.FirstOrDefault(c => c.Id == configuredId);
            if (match is not null)
            {
                return match;
            }
        }
        return counters.FirstOrDefault(c => c.IsPrimary) ?? counters.FirstOrDefault();
    }

    public static IReadOnlyList<DayCounterItem> UpcomingCounters(Context context, int take)
    {
        var today = DateTime.Today;
        return WidgetSnapshotStore.Load(context)
            .Where(c => c.TargetDate.Date >= today)
            .OrderBy(c => c.TargetDate)
            .Take(take)
            .ToList();
    }

    public static CountResult Count(DayCounterItem counter) => Counting.GetCountForToday(counter);

    public static Android.Graphics.Color ParseColor(string hex)
    {
        try
        {
            return Android.Graphics.Color.ParseColor(hex);
        }
        catch
        {
            return Android.Graphics.Color.ParseColor("#2196F3");
        }
    }

    public static PendingIntent? LaunchAppIntent(Context context)
    {
        var intent = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName!);
        return intent is null
            ? null
            : PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
    }
}

/// <summary>Broadcasts an update to every Annum widget provider.</summary>
public static class WidgetUpdater
{
    public static void UpdateAll()
    {
        try
        {
            var context = Android.App.Application.Context;
            var manager = AppWidgetManager.GetInstance(context)!;
            foreach (var providerType in new[] { typeof(Widget1x1Provider), typeof(Widget2x1Provider), typeof(WidgetLargeProvider) })
            {
                var component = new ComponentName(context, Java.Lang.Class.FromType(providerType));
                var ids = manager.GetAppWidgetIds(component);
                if (ids is { Length: > 0 })
                {
                    var intent = new Intent(context, providerType);
                    intent.SetAction(AppWidgetManager.ActionAppwidgetUpdate);
                    intent.PutExtra(AppWidgetManager.ExtraAppwidgetIds, ids);
                    context.SendBroadcast(intent);
                }
            }
        }
        catch
        {
            // Best-effort refresh.
        }
    }
}
