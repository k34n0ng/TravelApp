namespace TravelApp.Services;

/// <summary>
/// Which AMap capabilities the app is permitted to use. This is a usage restriction, separate from
/// technical availability (<see cref="IAMapAvailability"/>) and from user consent.
/// </summary>
/// <remarks>
/// MAP-ONLY RESTRICTION: until the owner confirms AMap sales has approved further capabilities,
/// only AMap map rendering is permitted (SDK initialisation for display, map view lifecycle, tiles,
/// labels, camera and zoom). AMap POI search, geocoding, routing/navigation, location and AMap Web
/// Services must not be invoked. The existing POI search implementation is kept, dormant, for
/// future activation; change <see cref="PoiSearchEnabled"/> only with the owner's explicit approval.
/// </remarks>
public static class AMapCapabilities
{
    /// <summary>AMap map rendering (the only permitted AMap capability).</summary>
    public static bool MapRenderingEnabled => true;

    /// <summary>AMap POI search. Disabled by the map-only restriction.</summary>
    public static bool PoiSearchEnabled => false;

    internal const string PoiSearchDisabledMessage =
        "AMap search is disabled: the app currently uses AMap for map display only, pending confirmation from AMap.";
}
