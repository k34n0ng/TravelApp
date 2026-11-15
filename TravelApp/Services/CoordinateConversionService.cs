using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Offline GCJ-02 / WGS-84 conversion for <see cref="MapPlace"/>. Uses the standard GCJ-02
/// forward transformation (Krasovsky 1940 ellipsoid constants) and a fixed-point iterative
/// inverse. Coverage decisions are delegated to <see cref="IGcj02CoverageRegion"/>.
/// </summary>
/// <remarks>
/// Check order for both directions: null place (throws), options (throws), cancellation
/// (throws), coordinate-system mismatch, invalid location, coverage, transformation.
/// All work is synchronous and CPU-bound.
/// </remarks>
public sealed class CoordinateConversionService : ICoordinateConversionService
{
    private const string OutsideMessage =
        "The location is outside the supported mainland-China GCJ-02 coverage region.";

    private const string NearBoundaryMessage =
        "The location is within the coverage safety margin of a boundary and was not converted.";

    private const string NoLocationMessage = "The place has no location.";

    private const string NonFiniteMessage = "The place's location is not a finite coordinate.";

    private const string OutOfRangeInputMessage =
        "The place's location is outside the legal latitude/longitude range.";

    private const string OutOfRangeResultMessage =
        "The transformation produced a coordinate outside the legal range.";

    private readonly IGcj02CoverageRegion _coverage;

    public CoordinateConversionService(IGcj02CoverageRegion coverage)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        _coverage = coverage;
    }

    /// <inheritdoc />
    public CoordinateConversionResult ConvertGcj02ToWgs84(
        MapPlace place,
        CoordinateConversionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(place);
        var resolved = ResolveOptions(options);
        cancellationToken.ThrowIfCancellationRequested();

        const CoordinateSystem source = CoordinateSystem.Gcj02;
        const CoordinateSystem target = CoordinateSystem.Wgs84;

        if (place.CoordinateSystem != source)
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.CoordinateSystemMismatch,
                MismatchMessage(source, place.CoordinateSystem));
        }

        if (!TryGetFiniteLocation(place, out var input, out var invalidMessage))
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.InvalidCoordinate,
                invalidMessage);
        }

        // Conservative prefilter on the GCJ-02 input (see IGcj02CoverageRegion).
        if (!_coverage.MayContainGcj02(input))
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.OutsideCoverage,
                OutsideMessage);
        }

        var inverse = Gcj02Transform.Inverse(
            input.Latitude,
            input.Longitude,
            resolved.ToleranceMetres,
            resolved.MaxIterations,
            cancellationToken);

        if (!inverse.Converged)
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"The inverse did not reach {resolved.ToleranceMetres} m "
                + $"within {resolved.MaxIterations} iterations.");

            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.NotConverged,
                message,
                inverse.Iterations,
                inverse.ResidualMetres);
        }

        // Defensive validation of the transformed coordinate.
        if (!IsLegal(inverse.Latitude, inverse.Longitude))
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.NotConverged,
                OutOfRangeResultMessage,
                inverse.Iterations,
                inverse.ResidualMetres);
        }

        var wgs84 = new GeoCoordinate(inverse.Latitude, inverse.Longitude);

        // Authoritative coverage classification on the converted WGS-84 position.
        return _coverage.ClassifyWgs84(wgs84) switch
        {
            CoverageClassification.Covered => Success(
                place,
                source,
                target,
                place.WithLocation(wgs84, target),
                inverse.Iterations,
                inverse.ResidualMetres),

            CoverageClassification.NearBoundary => Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.NearCoverageBoundary,
                NearBoundaryMessage,
                inverse.Iterations,
                inverse.ResidualMetres),

            _ => Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.OutsideCoverage,
                OutsideMessage,
                inverse.Iterations,
                inverse.ResidualMetres),
        };
    }

    /// <inheritdoc />
    public CoordinateConversionResult ConvertWgs84ToGcj02(
        MapPlace place,
        CoordinateConversionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(place);
        _ = ResolveOptions(options);
        cancellationToken.ThrowIfCancellationRequested();

        const CoordinateSystem source = CoordinateSystem.Wgs84;
        const CoordinateSystem target = CoordinateSystem.Gcj02;

        if (place.CoordinateSystem != source)
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.CoordinateSystemMismatch,
                MismatchMessage(source, place.CoordinateSystem));
        }

        if (!TryGetFiniteLocation(place, out var input, out var invalidMessage))
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.InvalidCoordinate,
                invalidMessage);
        }

        // Authoritative coverage classification on the WGS-84 input.
        switch (_coverage.ClassifyWgs84(input))
        {
            case CoverageClassification.Outside:
                return Failure(
                    place,
                    source,
                    target,
                    CoordinateConversionStatus.OutsideCoverage,
                    OutsideMessage);

            case CoverageClassification.NearBoundary:
                return Failure(
                    place,
                    source,
                    target,
                    CoordinateConversionStatus.NearCoverageBoundary,
                    NearBoundaryMessage);
        }

        var (gcjLatitude, gcjLongitude) =
            Gcj02Transform.Forward(input.Latitude, input.Longitude);

        // Defensive validation of the transformed coordinate.
        if (!IsLegal(gcjLatitude, gcjLongitude))
        {
            return Failure(
                place,
                source,
                target,
                CoordinateConversionStatus.InvalidCoordinate,
                OutOfRangeResultMessage,
                iterations: 1);
        }

        var gcj02 = new GeoCoordinate(gcjLatitude, gcjLongitude);

        // Closed-form transformation: 1 iteration, no numerical residual.
        return Success(
            place,
            source,
            target,
            place.WithLocation(gcj02, target),
            iterations: 1,
            residualMetres: null);
    }

    private static CoordinateConversionOptions ResolveOptions(CoordinateConversionOptions? options)
    {
        var resolved = options ?? CoordinateConversionOptions.Default;

        if (!double.IsFinite(resolved.ToleranceMetres) || resolved.ToleranceMetres <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                resolved.ToleranceMetres,
                "ToleranceMetres must be finite and greater than zero.");
        }

        if (resolved.MaxIterations < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                resolved.MaxIterations,
                "MaxIterations must be at least 1.");
        }

        return resolved;
    }

    private static bool TryGetFiniteLocation(
        MapPlace place,
        [NotNullWhen(true)] out GeoCoordinate? location,
        [NotNullWhen(false)] out string? message)
    {
        location = place.Location;
        if (location is null)
        {
            message = NoLocationMessage;
            return false;
        }

        if (!double.IsFinite(location.Latitude) || !double.IsFinite(location.Longitude))
        {
            location = null;
            message = NonFiniteMessage;
            return false;
        }

        if (!IsLegal(location.Latitude, location.Longitude))
        {
            location = null;
            message = OutOfRangeInputMessage;
            return false;
        }

        message = null;
        return true;
    }

    private static bool IsLegal(double latitude, double longitude) =>
        double.IsFinite(latitude) && double.IsFinite(longitude) &&
        latitude >= -90 && latitude <= 90 && longitude >= -180 && longitude <= 180;

    private static string MismatchMessage(CoordinateSystem expected, CoordinateSystem actual) =>
        $"Expected a {DisplayName(expected)} place but the place is {DisplayName(actual)}.";

    private static string DisplayName(CoordinateSystem system) => system switch
    {
        CoordinateSystem.Wgs84 => "WGS-84",
        CoordinateSystem.Gcj02 => "GCJ-02",
        _ => system.ToString(),
    };

    private static CoordinateConversionResult Success(
        MapPlace source,
        CoordinateSystem sourceSystem,
        CoordinateSystem targetSystem,
        MapPlace converted,
        int iterations,
        double? residualMetres) =>
        new()
        {
            Status = CoordinateConversionStatus.Success,
            Source = source,
            ConvertedPlace = converted,
            SourceSystem = sourceSystem,
            TargetSystem = targetSystem,
            Iterations = iterations,
            ResidualMetres = residualMetres,
            ErrorMessage = null,
        };

    private static CoordinateConversionResult Failure(
        MapPlace source,
        CoordinateSystem sourceSystem,
        CoordinateSystem targetSystem,
        CoordinateConversionStatus status,
        string message,
        int iterations = 0,
        double? residualMetres = null) =>
        new()
        {
            Status = status,
            Source = source,
            ConvertedPlace = null,
            SourceSystem = sourceSystem,
            TargetSystem = targetSystem,
            Iterations = iterations,
            ResidualMetres = residualMetres,
            ErrorMessage = message,
        };
}

/// <summary>
/// GCJ-02 mathematics. Internal; no SDK or network dependency.
/// </summary>
internal static class Gcj02Transform
{
    // Krasovsky 1940 ellipsoid constants used by the published GCJ-02 formula.
    private const double SemiMajorAxis = 6378245.0;
    private const double EccentricitySquared = 0.00669342162296594323;

    // Spherical radius used only to express the inverse residual in metres.
    internal const double EarthRadiusMetres = 6_371_008.8;

    internal readonly record struct InverseResult(
        bool Converged,
        double Latitude,
        double Longitude,
        int Iterations,
        double ResidualMetres);

    /// <summary>WGS-84 to GCJ-02 (closed form).</summary>
    internal static (double Latitude, double Longitude) Forward(double latitude, double longitude)
    {
        var x = longitude - 105.0;
        var y = latitude - 35.0;
        var dLat = TransformLatitude(x, y);
        var dLon = TransformLongitude(x, y);

        var radLat = latitude / 180.0 * Math.PI;
        var magic = Math.Sin(radLat);
        magic = 1 - EccentricitySquared * magic * magic;
        var sqrtMagic = Math.Sqrt(magic);

        dLat = dLat * 180.0
            / ((SemiMajorAxis * (1 - EccentricitySquared)) / (magic * sqrtMagic) * Math.PI);
        dLon = dLon * 180.0 / (SemiMajorAxis / sqrtMagic * Math.Cos(radLat) * Math.PI);

        return (latitude + dLat, longitude + dLon);
    }

    /// <summary>
    /// GCJ-02 to WGS-84 by fixed-point iteration: w(k+1) = w(k) - (forward(w(k)) - g),
    /// starting from w(0) = g. The residual after each iteration is the haversine distance
    /// between forward(w) and g. Stops when the residual is &lt;= tolerance, or after
    /// maxIterations (not converged). Cancellation is checked on every iteration.
    /// </summary>
    internal static InverseResult Inverse(
        double gcjLatitude,
        double gcjLongitude,
        double toleranceMetres,
        int maxIterations,
        CancellationToken cancellationToken)
    {
        var latitude = gcjLatitude;
        var longitude = gcjLongitude;
        var (fLat, fLon) = Forward(latitude, longitude);
        var residual = double.NaN;

        for (var i = 1; i <= maxIterations; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            latitude -= fLat - gcjLatitude;
            longitude -= fLon - gcjLongitude;

            (fLat, fLon) = Forward(latitude, longitude);
            residual = HaversineMetres(fLat, fLon, gcjLatitude, gcjLongitude);

            if (residual <= toleranceMetres)
            {
                return new InverseResult(true, latitude, longitude, i, residual);
            }
        }

        return new InverseResult(false, latitude, longitude, maxIterations, residual);
    }

    internal static double HaversineMetres(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        var p1 = latitude1 * Math.PI / 180.0;
        var p2 = latitude2 * Math.PI / 180.0;
        var dp = p2 - p1;
        var dl = (longitude2 - longitude1) * Math.PI / 180.0;
        var h = Math.Sin(dp / 2) * Math.Sin(dp / 2)
            + Math.Cos(p1) * Math.Cos(p2) * Math.Sin(dl / 2) * Math.Sin(dl / 2);
        return 2.0 * EarthRadiusMetres * Math.Asin(Math.Min(1.0, Math.Sqrt(h)));
    }

    private static double TransformLatitude(double x, double y)
    {
        var r = -100.0 + 2.0 * x + 3.0 * y + 0.2 * y * y + 0.1 * x * y
            + 0.2 * Math.Sqrt(Math.Abs(x));
        r += (20.0 * Math.Sin(6.0 * x * Math.PI) + 20.0 * Math.Sin(2.0 * x * Math.PI)) * 2.0 / 3.0;
        r += (20.0 * Math.Sin(y * Math.PI) + 40.0 * Math.Sin(y / 3.0 * Math.PI)) * 2.0 / 3.0;
        r += (160.0 * Math.Sin(y / 12.0 * Math.PI) + 320.0 * Math.Sin(y * Math.PI / 30.0))
            * 2.0 / 3.0;
        return r;
    }

    private static double TransformLongitude(double x, double y)
    {
        var r = 300.0 + x + 2.0 * y + 0.1 * x * x + 0.1 * x * y
            + 0.1 * Math.Sqrt(Math.Abs(x));
        r += (20.0 * Math.Sin(6.0 * x * Math.PI) + 20.0 * Math.Sin(2.0 * x * Math.PI)) * 2.0 / 3.0;
        r += (20.0 * Math.Sin(x * Math.PI) + 40.0 * Math.Sin(x / 3.0 * Math.PI)) * 2.0 / 3.0;
        r += (150.0 * Math.Sin(x / 12.0 * Math.PI) + 300.0 * Math.Sin(x / 30.0 * Math.PI))
            * 2.0 / 3.0;
        return r;
    }
}
