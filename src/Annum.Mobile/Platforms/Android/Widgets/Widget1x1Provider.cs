using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;

namespace Annum.Mobile.Widgets;

/// <summary>1x1 widget: just the day-count number, colored by the counter's ColorHex.</summary>
[BroadcastReceiver(Label = "Annum Day Count", Exported = true)]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData("android.appwidget.provider", Resource = "@xml/widget_1x1_info")]
public sealed class Widget1x1Provider : AppWidgetProvider
{
    public override void OnUpdate(Context context, AppWidgetManager appWidgetManager, int[] appWidgetIds)
    {
        foreach (var id in appWidgetIds)
        {
            var views = new RemoteViews(context.PackageName, Resource.Layout.widget_1x1);
            var counter = WidgetRenderer.ResolveCounter(context, id);

            if (counter is not null)
            {
                var count = WidgetRenderer.Count(counter);
                views.SetTextViewText(Resource.Id.widget_number, count.TotalDays.ToString());
                views.SetTextColor(Resource.Id.widget_number, WidgetRenderer.ParseColor(counter.ColorHex));
            }
            else
            {
                views.SetTextViewText(Resource.Id.widget_number, "—");
            }

            var pending = WidgetRenderer.LaunchAppIntent(context);
            if (pending is not null)
            {
                views.SetOnClickPendingIntent(Resource.Id.widget_root, pending);
            }

            appWidgetManager.UpdateAppWidget(id, views);
        }
    }
}
