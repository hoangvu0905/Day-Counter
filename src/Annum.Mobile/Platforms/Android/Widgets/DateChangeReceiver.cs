using Android.App;
using Android.Content;

namespace Annum.Mobile.Widgets;

/// <summary>
/// Refreshes all widgets when the system date changes (fires at midnight), on time/timezone
/// changes, and on boot — so the day-count number stays current without the app running.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[]
{
    Intent.ActionDateChanged,
    Intent.ActionTimeChanged,
    Intent.ActionTimezoneChanged,
    Intent.ActionBootCompleted,
})]
public sealed class DateChangeReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent) => WidgetUpdater.UpdateAll();
}
