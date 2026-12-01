using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Coordinate system assigned to Google Places results (owner decision, Task A).
/// </summary>
/// <remarks>
/// Mainland-China results (structured country component <c>CN</c>) are treated as GCJ-02: their
/// coordinates align with Google's mainland-China road data (Stage 4B and the LG V40 G1/G2 device
/// test), and they must not be converted again for Google's road map. This is a product decision,
/// not a datum published by Google. Hong Kong (<c>HK</c>), Macau (<c>MO</c>), Taiwan (<c>TW</c>)
/// and every other country stay WGS-84.
/// </remarks>
public static class GooglePlacesCoordinatePolicy
{
    public static CoordinateSystem ResolveCoordinateSystem(string? countryCode) =>
        string.Equals(countryCode?.Trim(), "CN", StringComparison.OrdinalIgnoreCase)
            ? CoordinateSystem.Gcj02
            : CoordinateSystem.Wgs84;
}
