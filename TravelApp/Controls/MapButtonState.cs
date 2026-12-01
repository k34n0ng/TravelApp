using Microsoft.Maui.Controls;
using TravelApp.Models;

namespace TravelApp.Controls;

/// <summary>
/// Attached visual state for the Live Map Search provider and Google layer buttons. Visual only:
/// the page's MapButtonStyle colours a button from this value. It does not change any command,
/// enablement or selection logic. (The style does not use IsEnabled conditions: they did not
/// re-evaluate when a command's CanExecute changed, leaving re-enabled buttons grey on Android.)
/// </summary>
public static class MapButtonState
{
    public static readonly BindableProperty StateProperty =
        BindableProperty.CreateAttached(
            "State",
            typeof(MapButtonVisualState),
            typeof(MapButtonState),
            MapButtonVisualState.Disabled);

    public static MapButtonVisualState GetState(BindableObject view) =>
        (MapButtonVisualState)view.GetValue(StateProperty);

    public static void SetState(BindableObject view, MapButtonVisualState value) =>
        view.SetValue(StateProperty, value);
}
