namespace TravelApp.Models;

/// <summary>
/// Visual state of a Live Map Search map button (provider or Google layer). Presentation only;
/// derived from the existing selection and command enablement, never used to change them.
/// </summary>
public enum MapButtonVisualState
{
    /// <summary>Not available (command disabled) and not selected: grey, black text.</summary>
    Disabled,

    /// <summary>Available (command enabled) and not selected: green, black text.</summary>
    Available,

    /// <summary>Currently shown map or layer: default selected colour, white text.</summary>
    Selected
}
