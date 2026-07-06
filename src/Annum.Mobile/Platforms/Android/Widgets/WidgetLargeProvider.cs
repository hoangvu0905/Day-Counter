using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;

namespace Annum.Mobile.Widgets;

/// <summary>
/// Large (2x2 / 4x2) widget with three selectable templates:
///   A (Overview)        — the primary counter prominently + the next 3 upcoming counters.
///   B (Mini)            — the primary counter with its target date.
///   C (Side-by-Side)    — the two most critical counters with equal weight.
/// </summary>
[BroadcastReceiver(Label = "Annum Overview", Exported = true)]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData("android.appwidget.provider", Resource = "@xml/widget_large_info")]
public sealed class WidgetLargeProvider : AppWidgetProvider
{
    public override void OnUpdate(Context context, AppWidgetManager appWidgetManager, int[] appWidgetIds)
    {
        foreach (var id in appWidgetIds)
        {
            var template = WidgetConfigStore.GetTemplate(context, id);
            var views = template switch
            {
                "B" => RenderMini(context, id),
                "C" => RenderSideBySide(context),
                _ => RenderOverview(context, id),
            };

            var pending = WidgetRenderer.LaunchAppIntent(context);
            if (pending is not null)
            {
                views.SetOnClickPendingIntent(Resource.Id.widget_root, pending);
            }

            appWidgetManager.UpdateAppWidget(id, views);
        }
    }

    private static RemoteViews RenderOverview(Context context, int widgetId)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.widget_large_a);
        var primary = WidgetRenderer.ResolveCounter(context, widgetId);

        if (primary is not null)
        {
            var count = WidgetRenderer.Count(primary);
            views.SetTextViewText(Resource.Id.widget_title, primary.Title);
            views.SetTextViewText(Resource.Id.widget_number, count.DisplayText);
            views.SetTextColor(Resource.Id.widget_number, WidgetRenderer.ParseColor(primary.ColorHex));
        }

        var upcoming = WidgetRenderer.UpcomingCounters(context, 3);
        int[] lineIds = { Resource.Id.widget_line1, Resource.Id.widget_line2, Resource.Id.widget_line3 };
        for (int i = 0; i < lineIds.Length; i++)
        {
            if (i < upcoming.Count)
            {
                var c = upcoming[i];
                views.SetTextViewText(lineIds[i], $"{c.Title} · {c.TargetDate:yyyy-MM-dd}");
            }
            else
            {
                views.SetTextViewText(lineIds[i], string.Empty);
            }
        }

        return views;
    }

    private static RemoteViews RenderMini(Context context, int widgetId)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.widget_large_b);
        var counter = WidgetRenderer.ResolveCounter(context, widgetId);

        if (counter is not null)
        {
            var count = WidgetRenderer.Count(counter);
            views.SetTextViewText(Resource.Id.widget_title, counter.Title);
            views.SetTextViewText(Resource.Id.widget_number, count.TotalDays.ToString());
            views.SetTextColor(Resource.Id.widget_number, WidgetRenderer.ParseColor(counter.ColorHex));
            views.SetTextViewText(Resource.Id.widget_subtitle, $"{counter.TargetDate:yyyy-MM-dd}");
        }

        return views;
    }

    private static RemoteViews RenderSideBySide(Context context)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.widget_large_c);
        var upcoming = WidgetRenderer.UpcomingCounters(context, 2);
        var all = WidgetSnapshotStore.Load(context);
        var primary = all.FirstOrDefault(c => c.IsPrimary);

        var left = primary ?? (upcoming.Count > 0 ? upcoming[0] : null);
        var right = upcoming.FirstOrDefault(c => left is null || c.Id != left.Id);

        Fill(views, Resource.Id.widget_left_title, Resource.Id.widget_left_number, left);
        Fill(views, Resource.Id.widget_right_title, Resource.Id.widget_right_number, right);
        return views;

        static void Fill(RemoteViews v, int titleId, int numberId, Core.Entities.DayCounterItem? c)
        {
            if (c is null)
            {
                v.SetTextViewText(titleId, "—");
                v.SetTextViewText(numberId, string.Empty);
                return;
            }
            v.SetTextViewText(titleId, c.Title);
            v.SetTextViewText(numberId, WidgetRenderer.Count(c).TotalDays.ToString());
            v.SetTextColor(numberId, WidgetRenderer.ParseColor(c.ColorHex));
        }
    }
}
