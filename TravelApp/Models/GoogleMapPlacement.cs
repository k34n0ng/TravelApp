namespace TravelApp.Models;

/// <summary>
/// Where a place is pinned on each Google Maps layer. Created by
/// <c>IGoogleMapPlacementService</c>; immutable apart from the lazily computed satellite position.
/// </summary>
/// <remarks>
/// <para>
/// Mainland China (owner decision, Task A): Google's road map is aligned with GCJ-02 and its
/// imagery with WGS-84. A GCJ-02 place is therefore pinned at its original coordinate on Road and
/// Hybrid (road overlays take priority) and at its GCJ-02 → WGS-84 conversion on Satellite. Every
/// other place uses its own coordinate on every layer.
/// </para>
/// <para>
/// <see cref="Place"/> is never modified. The satellite position is computed at most once, the
/// first time it is requested, so switching layers never converts again.
/// </para>
/// </remarks>
public sealed class GoogleMapPlacement
{
    private readonly Lazy<(MapPlace? Place, string? Notice)> _satellite;

    public GoogleMapPlacement(MapPlace place, Func<(MapPlace? Place, string? Notice)> satelliteFactory)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(satelliteFactory);

        Place = place;
        _satellite = new Lazy<(MapPlace?, string?)>(satelliteFactory, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>The place as prepared for Google Maps, with its original coordinate and datum.</summary>
    public MapPlace Place { get; }

    /// <summary>True when the layer-specific mainland-China rules apply (the place is GCJ-02).</summary>
    public bool UsesGcj02LayerRules => Place.CoordinateSystem == CoordinateSystem.Gcj02;

    /// <summary>
    /// The place to pin on <paramref name="layer"/>; null when no position is available for that
    /// layer (for example a GCJ-02 place whose conversion was refused near the coverage boundary).
    /// </summary>
    public MapPlace? GetMarkerPlace(GoogleMapLayer layer) =>
        layer == GoogleMapLayer.Satellite ? _satellite.Value.Place : Place;

    /// <summary>
    /// True when a layer switch moved the pin: both positions exist and differ. Used by the Android
    /// and iOS Google map handlers so the camera moves only when the marker coordinate changes
    /// (Road ↔ Hybrid, and every WGS-84 place, never move it).
    /// </summary>
    public static bool MarkerMoved(GeoCoordinate? previous, GeoCoordinate? current) =>
        previous != null && current != null &&
        (previous.Latitude != current.Latitude || previous.Longitude != current.Longitude);

    /// <summary>User-facing note for <paramref name="layer"/>; null when nothing needs explaining.</summary>
    public string? GetNotice(GoogleMapLayer layer)
    {
        if (!UsesGcj02LayerRules)
            return null;

        return layer == GoogleMapLayer.Satellite
            ? _satellite.Value.Notice
            : "Pin at the original GCJ-02 coordinate (mainland China; aligned with Google's road data).";
    }
}
