using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// The geographic region in which GCJ-02 applies (mainland China), used by
/// ICoordinateConversionService to decide whether a place may be converted.
/// Replaceable: the initial implementation uses rectangles; a polygon-based
/// implementation can be substituted without changing the conversion service.
/// </summary>
/// <remarks>
/// WGS-84 is the authoritative coordinate system for coverage classification.
/// A WGS-84 input is classified directly with ClassifyWgs84. A GCJ-02 input is first
/// screened with MayContainGcj02; if it passes, the converted WGS-84 result is
/// classified with ClassifyWgs84.
/// </remarks>
public interface IGcj02CoverageRegion
{
    /// <summary>
    /// POLICY: width, in metres, of the conservative NearBoundary band (1,500 m in the
    /// approved rectangle implementation). A WGS-84 position inside the region but closer
    /// than this distance to the region boundary is classified NearBoundary and is not
    /// converted. This value is a policy choice. It is not derived from, and does not
    /// bound, the GCJ-02 displacement.
    /// </summary>
    double SafetyMarginMetres { get; }

    /// <summary>
    /// Authoritative classification of a WGS-84 position: Covered (inside the region and
    /// at least SafetyMarginMetres from its boundary), NearBoundary (inside but closer),
    /// or Outside.
    /// </summary>
    /// <exception cref="ArgumentNullException">wgs84 is null.</exception>
    /// <exception cref="ArgumentException">A coordinate component is not finite.</exception>
    CoverageClassification ClassifyWgs84(GeoCoordinate wgs84);

    /// <summary>
    /// Conservative prefilter for a GCJ-02 coordinate, evaluated before the iterative
    /// inverse. Returns false only when the corresponding WGS-84 position cannot be
    /// inside the region, assuming the GCJ-02 displacement does not exceed the
    /// implementation's displacement bound.
    /// Prefilter radius = displacement bound + SafetyMarginMetres; the safety-margin term
    /// is extra headroom. The displacement bound (1,500 m in the approved rectangle
    /// implementation) is an EMPIRICAL ASSUMPTION supported by sampled grids, not a proven
    /// maximum, so this prefilter is not a mathematically proven guarantee. When a safe
    /// rejection cannot be established the method returns true, and the inverse result is
    /// classified with ClassifyWgs84.
    /// </summary>
    /// <exception cref="ArgumentNullException">gcj02 is null.</exception>
    /// <exception cref="ArgumentException">A coordinate component is not finite.</exception>
    bool MayContainGcj02(GeoCoordinate gcj02);
}
