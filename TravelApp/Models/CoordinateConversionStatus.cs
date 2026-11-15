namespace TravelApp.Models;

/// <summary>
/// Outcome of a GCJ-02 / WGS-84 conversion. Only <see cref="Success"/> produces a converted place.
/// </summary>
public enum CoordinateConversionStatus
{
    /// <summary>The place was converted.</summary>
    Success = 0,

    /// <summary>
    /// The place has no location, or the location is not a finite number. Also returned
    /// defensively if the forward (WGS-84 to GCJ-02) transformation produces an invalid or
    /// out-of-range coordinate.
    /// </summary>
    InvalidCoordinate,

    /// <summary>
    /// The place's coordinate system does not match the requested direction
    /// (for example a WGS-84 place passed to the GCJ-02 to WGS-84 conversion).
    /// Prevents converting in the wrong direction or converting twice.
    /// </summary>
    CoordinateSystemMismatch,

    /// <summary>The location is outside the supported mainland-China GCJ-02 coverage region.</summary>
    OutsideCoverage,

    /// <summary>
    /// The location is inside mainland China but within the coverage safety margin
    /// of a coverage boundary, so it is conservatively not converted.
    /// </summary>
    NearCoverageBoundary,

    /// <summary>
    /// The iterative inverse did not reach the tolerance within the iteration limit. Also
    /// returned defensively if the inverse (GCJ-02 to WGS-84) result is out of range.
    /// </summary>
    NotConverged
}
