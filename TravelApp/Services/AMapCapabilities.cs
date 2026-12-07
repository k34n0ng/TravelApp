namespace TravelApp.Services;

/// <summary>
/// Which AMap capabilities the app is permitted to use. This is a usage restriction, separate from
/// technical availability (<see cref="IAMapAvailability"/>) and from user consent.
/// </summary>
/// <remarks>
/// <para>
/// TEMPORARY FULL-CAPABILITY TEST (branch <c>test/amap-full-capability</c>, owner-authorised
/// 2026-12-07, Group A only): AMap POI search and the AMap search SDK features on the AMap test page
/// (geocoding, reverse geocoding, input tips, routes, district, weather) are switched on to find out
/// whether they work with the current AMap key. AMap location and AMap Web Services stay off.
/// Never merge this branch; return to <c>main</c> to restore the map-only restriction
/// (docs/live-map-search-baseline-2026-12-07.md).
/// </para>
/// <para>
/// MAP-ONLY RESTRICTION (main): until the owner confirms AMap sales has approved further capabilities,
/// only AMap map rendering is permitted (SDK initialisation for display, map view lifecycle, tiles,
/// labels, camera and zoom). AMap POI search, geocoding, routing/navigation, location and AMap Web
/// Services must not be invoked.
/// </para>
/// </remarks>
public static class AMapCapabilities
{
    /// <summary>AMap map rendering.</summary>
    public static bool MapRenderingEnabled => true;

    /// <summary>AMap POI search. TEMPORARY: enabled for the full-capability test (false on main).</summary>
    public static bool PoiSearchEnabled => true;

    /// <summary>
    /// AMap search SDK features on the temporary AMap test page (Group A). TEMPORARY: exists only on
    /// the test branch.
    /// </summary>
    public static bool FullCapabilityTestEnabled => true;

    internal const string PoiSearchDisabledMessage =
        "AMap search is disabled: the app currently uses AMap for map display only, pending confirmation from AMap.";
}
