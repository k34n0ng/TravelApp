namespace TravelApp.Models;

/// <summary>
/// Coordinate reference system of a <see cref="MapPlace.Location"/>.
/// Independent of <see cref="MapPlace.Provider"/>: the provider identifies
/// where a place came from, the coordinate system identifies how its
/// latitude/longitude must be interpreted.
/// </summary>
public enum CoordinateSystem
{
    /// <summary>WGS-84, the application's canonical internal representation.</summary>
    Wgs84 = 0,

    /// <summary>GCJ-02, the coordinate system used by maps of mainland China (e.g. AMap).</summary>
    Gcj02 = 1
}
