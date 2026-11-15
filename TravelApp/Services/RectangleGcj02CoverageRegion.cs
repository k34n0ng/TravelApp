using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// APPROXIMATE, CONSERVATIVE mainland-China GCJ-02 coverage built from WGS-84
/// latitude/longitude rectangles. A position is in the region when it lies inside at
/// least one inclusion rectangle and inside no exclusion rectangle (Hong Kong, Macau,
/// Taiwan, Penghu, Kinmen, Matsu). Rectangles are closed (edges belong to them).
/// </summary>
/// <remarks>
/// <para>
/// The rectangles are hand-drawn approximations, not official or surveyed borders.
/// Land borders are accurate only to roughly tens of kilometres. Some mainland
/// locations near borders (for example Beiji village, Heihe city, Fuyuan, Dandong)
/// are classified Outside. Small offshore islets may be misclassified. Errors are
/// intended to fall on the side of not converting.
/// </para>
/// <para>
/// KNOWN LIMITATION: the Macau peninsula exclusion's east edge is 113.562E. Macau New
/// Urban Zone A is therefore classified NearBoundary by this approximate model. This is
/// a model artefact, not a statement about territory. Extending the edge may overlap
/// the Zhuhai port of the Hong Kong-Zhuhai-Macau Bridge. Unresolved pending reliable
/// reference data.
/// </para>
/// <para>
/// Classification is always performed on WGS-84 positions. A position inside the
/// region but closer than SafetyMarginMetres to the boundary of
/// (union of inclusions) minus (union of exclusions) is NearBoundary. Internal seams
/// between overlapping or touching inclusions, and edges shared by adjacent
/// exclusions, are not boundaries.
/// </para>
/// <para>
/// Distances use a spherical Earth (radius 6,371,008.8 m) and a local planar
/// approximation around the query point. They are approximate, not geodetically exact.
/// </para>
/// <para>
/// Replace with a polygon-based IGcj02CoverageRegion when precise boundaries are needed.
/// </para>
/// </remarks>
public sealed class RectangleGcj02CoverageRegion : IGcj02CoverageRegion
{
    /// <summary>Policy: width of the conservative NearBoundary band, in metres.</summary>
    public const double DefaultSafetyMarginMetres = 1500.0;

    /// <summary>
    /// EMPIRICAL ASSUMPTION: upper bound on the GCJ-02 displacement inside the region,
    /// in metres. Used only to size the GCJ-02 prefilter radius. Sampled grids found a
    /// maximum of about 700 m inside the region; sampling is evidence, not proof.
    /// </summary>
    public const double DefaultDisplacementBoundMetres = 1500.0;

    internal const double MetresPerDegree = 6_371_008.8 * Math.PI / 180.0;

    /// <summary>
    /// Perpendicular offset for the side test. Correct only when no two distinct
    /// parallel rectangle coordinates are closer than 2 x SideEpsilonDegrees (enforced
    /// via MinimumParallelEdgeSpacingDegrees) and the offset is well above double
    /// precision for |coordinate| &lt;= 180 (about 3.5e4 times the spacing at 180).
    /// </summary>
    internal const double SideEpsilonDegrees = 1e-9;

    /// <summary>
    /// Distinct parallel edge coordinates must be MORE than this far apart
    /// (1000 x 2 x SideEpsilonDegrees). Spacing less than or equal to this is rejected.
    /// </summary>
    internal const double MinimumParallelEdgeSpacingDegrees = 2e-6;

    private const double BoxPadDegrees = 1e-6;
    private const double MinCosLatitude = 1e-6;

    /// <summary>A closed WGS-84 latitude/longitude rectangle, in degrees.</summary>
    public readonly record struct CoverageRectangle(
        string Name,
        double MinLatitude,
        double MinLongitude,
        double MaxLatitude,
        double MaxLongitude)
    {
        public bool Contains(double latitude, double longitude) =>
            latitude >= MinLatitude && latitude <= MaxLatitude &&
            longitude >= MinLongitude && longitude <= MaxLongitude;

        internal bool Intersects(
            double minLatitude,
            double minLongitude,
            double maxLatitude,
            double maxLongitude) =>
            MinLatitude <= maxLatitude && MaxLatitude >= minLatitude &&
            MinLongitude <= maxLongitude && MaxLongitude >= minLongitude;
    }

    private static readonly CoverageRectangle[] DefaultInclusions =
    [
        new("Hainan", 18.10, 108.55, 20.30, 111.10),
        new("Guangdong-Guangxi", 20.10, 108.10, 25.10, 117.30),
        new("Fujian-Zhejiang coast", 23.40, 115.00, 31.50, 122.80),
        new("Guangxi west", 22.45, 106.75, 25.10, 108.20),
        new("Guangxi-Yunnan east", 23.45, 104.90, 25.10, 106.85),
        new("Yunnan south-east", 22.95, 102.40, 25.10, 105.00),
        new("Yunnan central", 22.60, 99.60, 25.10, 102.50),
        new("Xishuangbanna", 21.90, 100.30, 22.70, 101.50),
        new("Yunnan Lincang", 23.70, 98.90, 25.10, 99.70),
        new("Yunnan Dehong-Tengchong", 24.20, 98.20, 25.10, 99.00),
        new("South-central", 25.00, 98.80, 28.50, 122.00),
        new("Central", 28.40, 98.30, 34.50, 122.50),
        new("Tibet east", 29.50, 91.70, 36.00, 98.40),
        new("Tibet Lhasa-Shigatse", 28.40, 86.00, 36.00, 91.80),
        new("Tibet Saga", 28.90, 85.10, 29.60, 86.10),
        new("Tibet Zhongba", 29.45, 83.60, 30.40, 86.10),
        new("Tibet west", 30.30, 81.30, 36.00, 86.10),
        new("Tibet Ngari", 31.50, 79.60, 36.00, 81.40),
        new("Aksai Chin-Kunlun", 34.80, 78.60, 37.50, 86.10),
        new("Tarim west", 36.40, 75.60, 40.20, 86.10),
        new("Tarim north A", 40.00, 76.60, 40.80, 86.10),
        new("Tarim north B", 40.70, 79.00, 41.60, 86.10),
        new("Tarim north C", 41.50, 80.40, 42.30, 86.10),
        new("Urumqi-Turpan", 42.00, 80.90, 44.60, 92.30),
        new("Hami", 42.00, 92.00, 43.90, 94.50),
        new("Hami east", 42.00, 94.40, 42.80, 95.80),
        new("Bortala", 44.50, 81.30, 45.10, 82.90),
        new("Dzungaria", 44.50, 82.80, 46.00, 90.00),
        new("Tacheng-Fuyun", 45.90, 83.60, 47.30, 90.00),
        new("Altay", 47.20, 86.40, 48.60, 88.40),
        new("Qinghai-Gansu", 34.00, 86.00, 42.20, 101.00),
        new("North China", 33.50, 100.80, 41.30, 123.80),
        new("Liaoning-Inner Mongolia", 41.20, 107.50, 42.30, 124.90),
        new("Inner Mongolia-Jilin south", 42.20, 111.50, 43.40, 128.00),
        new("Inner Mongolia-Jilin", 43.30, 113.00, 44.40, 130.80),
        new("Heilongjiang south", 44.30, 117.00, 45.40, 131.00),
        new("Heilongjiang central", 45.30, 120.20, 47.70, 132.00),
        new("Heilongjiang east", 46.00, 130.50, 47.60, 134.20),
        new("Heilongjiang north", 47.60, 120.20, 49.50, 127.60),
        new("Heilongjiang Amur", 47.60, 127.50, 48.70, 130.40),
        new("Hulunbuir Hailar", 48.50, 118.50, 49.80, 120.40),
        new("Heihe", 48.50, 125.20, 50.20, 127.30),
        new("Greater Khingan", 49.40, 121.70, 53.00, 125.30),
        new("Mohe", 52.90, 121.90, 53.40, 124.30),
    ];

    private static readonly CoverageRectangle[] DefaultExclusions =
    [
        // Hong Kong: main territory, then stepped strips along the Shenzhen River.
        new("Hong Kong south", 22.130, 113.820, 22.440, 114.450),
        new("Hong Kong Yuen Long-Tai Po", 22.430, 113.960, 22.505, 114.400),
        new("Hong Kong Lok Ma Chau", 22.500, 114.030, 22.515, 114.100),
        new("Hong Kong Lo Wu-Sheung Shui", 22.500, 114.100, 22.530, 114.160),
        new("Hong Kong Ta Kwu Ling-Sha Tau Kok", 22.500, 114.160, 22.545, 114.230),
        // West edge 114.230 (corrected from 114.240; closes a 1 km gap at Sha Tau Kok).
        new("Hong Kong Starling Inlet-Mirs Bay", 22.500, 114.230, 22.555, 114.400),

        // Macau. East edge 113.562 retained: see the Zone A limitation in the remarks.
        new("Macau peninsula", 22.180, 113.528, 22.217, 113.562),
        new("Macau Taipa-Cotai-Coloane", 22.105, 113.553, 22.165, 113.600),

        // Taiwan-administered areas.
        new("Taiwan", 21.850, 119.950, 25.350, 122.050),
        new("Penghu", 23.150, 119.250, 23.850, 119.750),
        new("Kinmen", 24.380, 118.215, 24.525, 118.500),
        new("Matsu", 25.930, 119.905, 26.400, 120.520),
    ];

    private readonly CoverageRectangle[] _inclusions;
    private readonly CoverageRectangle[] _exclusions;

    /// <summary>Creates the approved mainland-China region with the default 1,500 m values.</summary>
    public RectangleGcj02CoverageRegion()
        : this(
            DefaultInclusions,
            DefaultExclusions,
            DefaultSafetyMarginMetres,
            DefaultDisplacementBoundMetres)
    {
    }

    /// <summary>Creates a region from custom rectangles (used by geometry unit tests).</summary>
    internal RectangleGcj02CoverageRegion(
        IReadOnlyList<CoverageRectangle> inclusions,
        IReadOnlyList<CoverageRectangle> exclusions,
        double safetyMarginMetres,
        double displacementBoundMetres)
    {
        ArgumentNullException.ThrowIfNull(inclusions);
        ArgumentNullException.ThrowIfNull(exclusions);

        if (!double.IsFinite(safetyMarginMetres) || safetyMarginMetres < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(safetyMarginMetres), "Must be finite and non-negative.");
        }

        if (!double.IsFinite(displacementBoundMetres) || displacementBoundMetres < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displacementBoundMetres), "Must be finite and non-negative.");
        }

        _inclusions = inclusions.ToArray();
        _exclusions = exclusions.ToArray();
        ValidateRectangles(_inclusions, _exclusions);

        SafetyMarginMetres = safetyMarginMetres;
        DisplacementBoundMetres = displacementBoundMetres;
        Inclusions = Array.AsReadOnly(_inclusions);
        Exclusions = Array.AsReadOnly(_exclusions);
    }

    /// <inheritdoc />
    public double SafetyMarginMetres { get; }

    /// <summary>EMPIRICAL ASSUMPTION; see DefaultDisplacementBoundMetres.</summary>
    public double DisplacementBoundMetres { get; }

    public IReadOnlyList<CoverageRectangle> Inclusions { get; }

    public IReadOnlyList<CoverageRectangle> Exclusions { get; }

    /// <inheritdoc />
    public CoverageClassification ClassifyWgs84(GeoCoordinate wgs84)
    {
        ArgumentNullException.ThrowIfNull(wgs84);
        EnsureFinite(wgs84, nameof(wgs84));

        var lat = wgs84.Latitude;
        var lon = wgs84.Longitude;

        if (!IsInRegion(lat, lon))
        {
            return CoverageClassification.Outside;
        }

        if (SafetyMarginMetres <= 0)
        {
            return CoverageClassification.Covered;
        }

        var boundary = BoundaryDistanceMetres(lat, lon, SafetyMarginMetres);
        return boundary < SafetyMarginMetres
            ? CoverageClassification.NearBoundary
            : CoverageClassification.Covered;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Search radius R = DisplacementBoundMetres + SafetyMarginMetres. Rejects only when
    /// (a) the input is more than R from every inclusion rectangle, or (b) it is more than
    /// R deep inside a single exclusion rectangle. Both distances are deliberately
    /// under-estimated. Under the displacement assumption the WGS-84 position is then
    /// Outside. Otherwise returns true and leaves the decision to the inverse result.
    /// </remarks>
    public bool MayContainGcj02(GeoCoordinate gcj02)
    {
        ArgumentNullException.ThrowIfNull(gcj02);
        EnsureFinite(gcj02, nameof(gcj02));

        var lat = gcj02.Latitude;
        var lon = gcj02.Longitude;
        var radius = DisplacementBoundMetres + SafetyMarginMetres;

        // Latitude span of the search radius (meridian arc on the sphere).
        var radiusDegrees = radius / MetresPerDegree;

        var nearInclusion = false;
        foreach (var r in _inclusions)
        {
            // Nearest point of the rectangle: clamp latitude and longitude independently.
            var clampedLat = Math.Clamp(lat, r.MinLatitude, r.MaxLatitude);
            var clampedLon = Math.Clamp(lon, r.MinLongitude, r.MaxLongitude);

            var dy = Math.Abs(lat - clampedLat) * MetresPerDegree;
            if (dy > radius)
            {
                continue;
            }

            // Smallest longitude scale of the two latitudes: under-estimates distance.
            var cosLow = CosAt(Math.Max(Math.Abs(lat), Math.Abs(clampedLat)));
            var dx = Math.Abs(lon - clampedLon) * MetresPerDegree * cosLow;

            if (Math.Sqrt(dx * dx + dy * dy) <= radius)
            {
                nearInclusion = true;
                break;
            }
        }

        if (!nearInclusion)
        {
            return false;
        }

        foreach (var r in _exclusions)
        {
            if (!r.Contains(lat, lon))
            {
                continue;
            }

            // Smallest longitude scale anywhere within the radius: under-estimates depth.
            var cosLow = CosAt(Math.Abs(lat) + radiusDegrees);
            var depthLat = Math.Min(lat - r.MinLatitude, r.MaxLatitude - lat) * MetresPerDegree;
            var depthLon = Math.Min(lon - r.MinLongitude, r.MaxLongitude - lon)
                * MetresPerDegree * cosLow;

            if (Math.Min(depthLat, depthLon) > radius)
            {
                return false;
            }
        }

        return true;
    }

    internal bool IsInRegion(double latitude, double longitude)
    {
        var inside = false;
        foreach (var r in _inclusions)
        {
            if (r.Contains(latitude, longitude))
            {
                inside = true;
                break;
            }
        }

        if (!inside)
        {
            return false;
        }

        foreach (var r in _exclusions)
        {
            if (r.Contains(latitude, longitude))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Distance in metres from (latitude, longitude) to the boundary of
    /// (union of inclusions) minus (union of exclusions). Accurate within the local
    /// planar approximation (not mathematically exact) when that distance is less than
    /// searchRadiusMetres; otherwise returns a value &gt;= the radius or +Infinity.
    /// Every rectangle edge inside the search box is split at all relevant rectangle
    /// coordinates; a piece counts as boundary only if region membership differs on its
    /// two sides.
    /// </summary>
    internal double BoundaryDistanceMetres(
        double latitude,
        double longitude,
        double searchRadiusMetres)
    {
        var cosLat = Math.Cos(latitude * Math.PI / 180.0);
        if (cosLat < MinCosLatitude)
        {
            return 0.0;
        }

        var kLat = MetresPerDegree;
        var kLon = MetresPerDegree * cosLat;
        var boxMinLat = latitude - searchRadiusMetres / kLat;
        var boxMaxLat = latitude + searchRadiusMetres / kLat;
        var boxMinLon = longitude - searchRadiusMetres / kLon;
        var boxMaxLon = longitude + searchRadiusMetres / kLon;

        var relevant = new List<CoverageRectangle>();
        AddRelevant(_inclusions, relevant, boxMinLat, boxMinLon, boxMaxLat, boxMaxLon);
        AddRelevant(_exclusions, relevant, boxMinLat, boxMinLon, boxMaxLat, boxMaxLon);

        var latBreaks = new List<double>(relevant.Count * 2);
        var lonBreaks = new List<double>(relevant.Count * 2);
        foreach (var r in relevant)
        {
            latBreaks.Add(r.MinLatitude);
            latBreaks.Add(r.MaxLatitude);
            lonBreaks.Add(r.MinLongitude);
            lonBreaks.Add(r.MaxLongitude);
        }

        var best = double.PositiveInfinity;

        foreach (var r in relevant)
        {
            // Horizontal edges (constant latitude y), clipped to the box in longitude.
            foreach (var y in new[] { r.MinLatitude, r.MaxLatitude })
            {
                if (y < boxMinLat || y > boxMaxLat)
                {
                    continue;
                }

                var x0 = Math.Max(r.MinLongitude, boxMinLon);
                var x1 = Math.Min(r.MaxLongitude, boxMaxLon);
                if (x1 <= x0)
                {
                    continue;
                }

                var cuts = Cuts(x0, x1, lonBreaks);
                for (var k = 0; k + 1 < cuts.Count; k++)
                {
                    var a = cuts[k];
                    var b = cuts[k + 1];
                    if (b <= a)
                    {
                        continue;
                    }

                    var mid = 0.5 * (a + b);
                    var north = IsInRegion(y + SideEpsilonDegrees, mid);
                    var south = IsInRegion(y - SideEpsilonDegrees, mid);
                    if (north == south)
                    {
                        // Seam, shared edge, or edge not bordering the region.
                        continue;
                    }

                    var dx = (Math.Clamp(longitude, a, b) - longitude) * kLon;
                    var dy = (y - latitude) * kLat;
                    best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
                }
            }

            // Vertical edges (constant longitude x), clipped to the box in latitude.
            foreach (var x in new[] { r.MinLongitude, r.MaxLongitude })
            {
                if (x < boxMinLon || x > boxMaxLon)
                {
                    continue;
                }

                var y0 = Math.Max(r.MinLatitude, boxMinLat);
                var y1 = Math.Min(r.MaxLatitude, boxMaxLat);
                if (y1 <= y0)
                {
                    continue;
                }

                var cuts = Cuts(y0, y1, latBreaks);
                for (var k = 0; k + 1 < cuts.Count; k++)
                {
                    var a = cuts[k];
                    var b = cuts[k + 1];
                    if (b <= a)
                    {
                        continue;
                    }

                    var mid = 0.5 * (a + b);
                    var east = IsInRegion(mid, x + SideEpsilonDegrees);
                    var west = IsInRegion(mid, x - SideEpsilonDegrees);
                    if (east == west)
                    {
                        // Seam, shared edge, or edge not bordering the region.
                        continue;
                    }

                    var dy = (Math.Clamp(latitude, a, b) - latitude) * kLat;
                    var dx = (x - longitude) * kLon;
                    best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
                }
            }
        }

        return best;
    }

    private static void AddRelevant(
        CoverageRectangle[] source,
        List<CoverageRectangle> target,
        double minLat,
        double minLon,
        double maxLat,
        double maxLon)
    {
        foreach (var r in source)
        {
            var hit = r.Intersects(
                minLat - BoxPadDegrees,
                minLon - BoxPadDegrees,
                maxLat + BoxPadDegrees,
                maxLon + BoxPadDegrees);

            if (hit)
            {
                target.Add(r);
            }
        }
    }

    private static List<double> Cuts(double a, double b, List<double> breaks)
    {
        var cuts = new List<double>(breaks.Count + 2) { a, b };
        foreach (var v in breaks)
        {
            if (v > a && v < b)
            {
                cuts.Add(v);
            }
        }

        cuts.Sort();
        return cuts;
    }

    private static double CosAt(double absLatitudeDegrees) =>
        Math.Cos(Math.Min(90.0, absLatitudeDegrees) * Math.PI / 180.0);

    private static void EnsureFinite(GeoCoordinate coordinate, string paramName)
    {
        if (!double.IsFinite(coordinate.Latitude) || !double.IsFinite(coordinate.Longitude))
        {
            throw new ArgumentException("Coordinate must be finite.", paramName);
        }
    }

    private static void ValidateRectangles(
        CoverageRectangle[] inclusions,
        CoverageRectangle[] exclusions)
    {
        if (inclusions.Length == 0)
        {
            throw new ArgumentException(
                "At least one inclusion rectangle is required.", nameof(inclusions));
        }

        var lats = new List<double>();
        var lons = new List<double>();

        foreach (var r in inclusions.Concat(exclusions))
        {
            var finite = double.IsFinite(r.MinLatitude) && double.IsFinite(r.MaxLatitude)
                && double.IsFinite(r.MinLongitude) && double.IsFinite(r.MaxLongitude);
            if (!finite)
            {
                throw new ArgumentException($"Rectangle '{r.Name}' has a non-finite coordinate.");
            }

            var inRange = r.MinLatitude >= -90 && r.MaxLatitude <= 90
                && r.MinLongitude >= -180 && r.MaxLongitude <= 180;
            if (!inRange)
            {
                throw new ArgumentException($"Rectangle '{r.Name}' is outside the legal range.");
            }

            if (!(r.MinLatitude < r.MaxLatitude && r.MinLongitude < r.MaxLongitude))
            {
                throw new ArgumentException($"Rectangle '{r.Name}' must have Min < Max.");
            }

            lats.Add(r.MinLatitude);
            lats.Add(r.MaxLatitude);
            lons.Add(r.MinLongitude);
            lons.Add(r.MaxLongitude);
        }

        // Side-test assumption: distinct parallel edges must be MORE than
        // MinimumParallelEdgeSpacingDegrees apart. Spacing <= the limit is rejected.
        var tooClose = MinimumPositiveGap(lats) <= MinimumParallelEdgeSpacingDegrees
            || MinimumPositiveGap(lons) <= MinimumParallelEdgeSpacingDegrees;
        if (tooClose)
        {
            throw new ArgumentException(
                "Distinct parallel rectangle edges are not far enough apart for the side test.");
        }
    }

    private static double MinimumPositiveGap(List<double> values)
    {
        var sorted = values.Distinct().Order().ToArray();
        var min = double.PositiveInfinity;
        for (var i = 1; i < sorted.Length; i++)
        {
            min = Math.Min(min, sorted[i] - sorted[i - 1]);
        }

        return min;
    }
}
