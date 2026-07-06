using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.OS;
using Android.Widget;

namespace Annum.Mobile.Widgets;

/// <summary>
/// Shown when a widget is added: lets the user pick which counter the widget tracks
/// (or fall back to the primary). The chosen counter/template is stored per appWidgetId.
/// </summary>
[Activity(Name = "vn.elca.annum.WidgetConfigActivity", Exported = true, Label = "Choose counter")]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetConfigure })]
public sealed class WidgetConfigActivity : Activity
{
    private int _widgetId = AppWidgetManager.InvalidAppwidgetId;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // If the user backs out, the widget host must not add the widget.
        SetResult(Result.Canceled);

        _widgetId = Intent?.Extras?.GetInt(AppWidgetManager.ExtraAppwidgetId, AppWidgetManager.InvalidAppwidgetId)
                    ?? AppWidgetManager.InvalidAppwidgetId;
        if (_widgetId == AppWidgetManager.InvalidAppwidgetId)
        {
            Finish();
            return;
        }

        SetContentView(Resource.Layout.widget_config);

        var counters = WidgetSnapshotStore.Load(this);
        var labels = counters.Select(c => c.Title).ToList();
        labels.Add("(use primary counter)");

        var list = FindViewById<ListView>(Resource.Id.config_list)!;
        list.Adapter = new ArrayAdapter<string>(this, Android.Resource.Layout.SimpleListItem1, labels);
        list.ItemClick += (_, e) =>
        {
            if (e.Position < counters.Count)
            {
                WidgetConfigStore.SetCounter(this, _widgetId, counters[e.Position].Id, template: "A");
            }
            else
            {
                WidgetConfigStore.Clear(this, _widgetId);
            }
            Complete();
        };
    }

    private void Complete()
    {
        WidgetUpdater.UpdateAll();

        var result = new Intent();
        result.PutExtra(AppWidgetManager.ExtraAppwidgetId, _widgetId);
        SetResult(Result.Ok, result);
        Finish();
    }
}
