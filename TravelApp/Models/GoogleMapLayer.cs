namespace TravelApp.Models;

/// <summary>
/// Google Maps base layer shown by <c>GoogleMapView</c>. Road is the default.
/// </summary>
public enum GoogleMapLayer
{
    /// <summary>Default road map.</summary>
    Road,

    /// <summary>Satellite imagery without labels.</summary>
    Satellite,

    /// <summary>Satellite imagery with road overlays and labels.</summary>
    Hybrid
}
