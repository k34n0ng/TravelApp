using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Offline, provider-agnostic conversion of a <see cref="MapPlace"/> between GCJ-02 and
/// WGS-84. Independent of Google Maps, AMap, NAVER Maps and UI components.
/// </summary>
/// <remarks>
/// <para>
/// Both methods are SYNCHRONOUS and CPU-bound. They do no I/O and complete quickly, but a
/// caller on the UI thread may run them on a background thread where responsiveness matters.
/// </para>
/// <para>
/// Each method returns a <see cref="CoordinateConversionResult"/>. On success,
/// <see cref="CoordinateConversionResult.ConvertedPlace"/> is a NEW place: every property is
/// copied from the input except <see cref="MapPlace.Location"/> and
/// <see cref="MapPlace.CoordinateSystem"/>. The input place is never modified.
/// </para>
/// <para>
/// Expected domain outcomes are reported in the result, not thrown:
/// <see cref="CoordinateConversionStatus.CoordinateSystemMismatch"/>,
/// <see cref="CoordinateConversionStatus.InvalidCoordinate"/>,
/// <see cref="CoordinateConversionStatus.OutsideCoverage"/>,
/// <see cref="CoordinateConversionStatus.NearCoverageBoundary"/> and
/// <see cref="CoordinateConversionStatus.NotConverged"/>.
/// </para>
/// <para>
/// The numerical residual reported for the inverse measures convergence only. It says
/// nothing about the accuracy of the original coordinate or agreement with independent
/// geographic reference data.
/// </para>
/// <para>
/// Collections of places can be converted by calling these methods per place; each result
/// carries its <see cref="CoordinateConversionResult.Source"/> for correlation.
/// </para>
/// </remarks>
public interface ICoordinateConversionService
{
    /// <summary>
    /// Converts a GCJ-02 place to WGS-84 using the iterative inverse of the GCJ-02 forward
    /// transformation. The GCJ-02 input is screened with
    /// <see cref="IGcj02CoverageRegion.MayContainGcj02"/>; the converted WGS-84 position is
    /// then classified with <see cref="IGcj02CoverageRegion.ClassifyWgs84"/>.
    /// </summary>
    /// <param name="place">A place whose <see cref="MapPlace.CoordinateSystem"/> is Gcj02.</param>
    /// <param name="options">Numerical options; null uses CoordinateConversionOptions.Default.</param>
    /// <param name="cancellationToken">Checked before conversion and on every iteration.</param>
    /// <exception cref="ArgumentNullException"><paramref name="place"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The options are invalid.</exception>
    /// <exception cref="OperationCanceledException">Cancellation was requested.</exception>
    CoordinateConversionResult ConvertGcj02ToWgs84(
        MapPlace place,
        CoordinateConversionOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Converts a WGS-84 place to GCJ-02 using the closed-form forward transformation. The
    /// WGS-84 input is classified with <see cref="IGcj02CoverageRegion.ClassifyWgs84"/>
    /// before converting. The options are validated but do not affect the forward result.
    /// </summary>
    /// <param name="place">A place whose <see cref="MapPlace.CoordinateSystem"/> is Wgs84.</param>
    /// <param name="options">Validated for consistency; not used by the forward transformation.</param>
    /// <param name="cancellationToken">Checked before conversion.</param>
    /// <exception cref="ArgumentNullException"><paramref name="place"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The options are invalid.</exception>
    /// <exception cref="OperationCanceledException">Cancellation was requested.</exception>
    CoordinateConversionResult ConvertWgs84ToGcj02(
        MapPlace place,
        CoordinateConversionOptions? options = null,
        CancellationToken cancellationToken = default);
}
