using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;

namespace Annum.Mobile.Widgets;

/// <summary>2x1 widget: the counter's title and the day-count number.</summary>
[BroadcastReceiver(Label = "Annum Day Count (wide)", Exported = true)]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData("android.appwidget.provider", Resource = "@xml/widget_2x1_info")]
public sealed class Widget2x1Provider : AppWidgetProvider
{
    public override void OnUpdate(Context context, AppWidgetManager appWidgetManager, int[] appWidgetIds)
    {
        foreach (var id in appWidgetIds)
        {
            var views = new RemoteViews(context.PackageName, Resource.Layout.widget_2x1);
            var counter = WidgetRenderer.ResolveCounter(context, id);

            if (counter is not null)
            {
                var count = WidgetRenderer.Count(counter);
                views.SetTextViewText(Resource.Id.widget_title, counter.Title);
                views.SetTextViewText(Resource.Id.widget_number, count.DisplayText);
                views.SetTextColor(Resource.Id.widget_number, WidgetRenderer.ParseColor(counter.ColorHex));
            }
            else
            {
                views.SetTextViewText(Resource.Id.widget_title, "Annum");
                views.SetTextViewText(Resource.Id.widget_number, "No counter");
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
