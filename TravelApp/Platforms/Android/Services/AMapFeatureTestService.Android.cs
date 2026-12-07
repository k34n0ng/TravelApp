using System.Diagnostics;
using System.Globalization;
using Com.Amap.Api.Services.Core;
using Com.Amap.Api.Services.District;
using Com.Amap.Api.Services.Geocoder;
using Com.Amap.Api.Services.Help;
using Com.Amap.Api.Services.Poisearch;
using Com.Amap.Api.Services.Route;
using Com.Amap.Api.Services.Weather;
using TravelApp.Models;
using AndroidLog = Android.Util.Log;

namespace TravelApp.Services;

/// <summary>
/// TEMPORARY (AMap full-capability test branch), Android part: calls each AMap search SDK feature
/// (AMap Overseas Android SDK, com.amap.api.services.*) once, on a worker thread, and classifies
/// the outcome. Results are also written to logcat with the tag <see cref="LogTag"/>. No key or
/// other credential is read, logged or reported here; the SDK reads its key from the manifest.
/// </summary>
/// <remarks>
/// Test inputs are the owner's eight Chengdu/Emei test locations: names and coordinates as supplied
/// (obtained from AMap's website, expected GCJ-02, NOT verified ground truth). They are used only as
/// request inputs and for reporting distances; nothing is converted.
/// </remarks>
public sealed partial class AMapFeatureTestService
{
    private const string LogTag = "MerbyteAMapTest";
    private const string Chengdu = "成都";

    private static readonly (string English, string Chinese, double Lat, double Lon)[] TestLocations =
    {
        ("CHENGDU RESEARCH BASE OF GIANT PANDA BREEDING (SOUTH GATE)", "成都大熊猫繁育研究基地(南门)", 30.7322, 104.1456),
        ("CHENGDU PLAZA CENTRAL", "成都中环广场", 30.6561, 104.0719),
        ("DAQI TEA HOUSE HAOJIE CHUNXIAO", "大旗茶馆豪杰春宵", 30.6605, 104.0502),
        ("DAMIAO HOT POT THEATRE", "大妙·火锅剧场", 30.6702, 104.1231),
        ("BAOSHIFU PASTRY (CHUNXI ROAD BRANCH)", "鲍师傅糕点(春熙路店)", 30.6560, 104.0736),
        ("CHENGDU EAST RAILWAY STATION", "成都东站", 30.6286, 104.1408),
        ("EMEI MOUNTAIN-GOLD TOP", "峨眉山-金顶", 29.5201, 103.3374),
        ("CHENGDU CHUNXI ROAD VOCO HOTEL", "成都春熙路voco酒店", 30.6557, 104.0720),
    };

    // AMap error codes that mean "AMap refused the request" (key, signature, entitlement, quota).
    private static readonly Dictionary<int, string> RefusalMeanings = new()
    {
        [1001] = "developer signature check failed",
        [1002] = "AMap key invalid or expired",
        [1003] = "requested service does not exist for this key",
        [1004] = "daily query limit exceeded",
        [1005] = "access too frequent",
        [1006] = "invalid user IP",
        [1007] = "invalid user domain",
        [1008] = "MD5/SHA-1 security code (package + signing certificate) check failed",
        [1009] = "key does not match the bound platform",
        [1010] = "IP query limit exceeded",
        [1012] = "insufficient privileges: service request refused",
        [1013] = "key was deleted by the developer",
        [2101] = "key not enabled for the 'nearby' feature",
        [4002] = "share: user signature check failed",
    };

    partial void RunPlatform(
        IProgress<AMapFeatureTestResult>? progress,
        CancellationToken cancellationToken,
        ref Task<IReadOnlyList<AMapFeatureTestResult>>? run)
    {
        run = Task.Run(() => RunAll(progress, cancellationToken), cancellationToken);
    }

    private static IReadOnlyList<AMapFeatureTestResult> RunAll(
        IProgress<AMapFeatureTestResult>? progress,
        CancellationToken cancellationToken)
    {
        var context = global::Android.App.Application.Context;

        // Required by the AMap search SDK before constructing any search object; consent was
        // obtained by the caller (IMapPrivacyConsentService).
        ServiceSettings.UpdatePrivacyShow(context, true, true);
        ServiceSettings.UpdatePrivacyAgree(context, true);

        var panda = Point(0);
        var plaza = Point(1);
        var baoshifu = Point(4);
        var eastStation = Point(5);
        string? poiIdFromSearch = null;

        var tests = new List<(string Feature, Func<(AMapFeatureTestOutcome, string)> Body)>
        {
            ("POI keyword search (English)", () =>
            {
                var items = SearchPoi(context, "Chengdu East Railway Station", string.Empty, "en");
                return Describe(items.Count, () => DescribePoi(items[0], eastStation));
            }),
            ("POI keyword search (Chinese, city 成都)", () =>
            {
                var items = SearchPoi(context, "成都东站", Chengdu, "zh-CN");
                poiIdFromSearch = items.FirstOrDefault()?.PoiId;
                return Describe(items.Count, () => DescribePoi(items[0], eastStation));
            }),
            ("POI detail by ID", () =>
            {
                if (string.IsNullOrEmpty(poiIdFromSearch))
                {
                    return (AMapFeatureTestOutcome.NotRun, "No POI ID available (the Chinese POI search returned none).");
                }

                var item = new PoiSearch(context, new PoiSearch.Query(string.Empty, string.Empty, string.Empty))
                    .SearchPOIId(poiIdFromSearch);
                return item == null
                    ? (AMapFeatureTestOutcome.NoResult, "AMap returned no POI for the ID.")
                    : (AMapFeatureTestOutcome.Works, DescribePoi(item, eastStation));
            }),
            ("Geocoding (address → coordinate)", () =>
            {
                var addresses = new GeocodeSearch(context)
                    .GetFromLocationName(new GeocodeQuery("四川省成都市成华区成都东站", Chengdu));
                return Describe(addresses?.Count ?? 0, () =>
                {
                    var a = addresses![0];
                    return $"{a.FormatAddress} (level {a.Level}) at {Format(a.LatLonPoint)}" +
                           DistanceText(a.LatLonPoint, eastStation, "成都东站 test point");
                });
            }),
            ("Reverse geocoding (coordinate → address)", () =>
            {
                var address = new GeocodeSearch(context)
                    .GetFromLocation(new RegeocodeQuery(panda, 200f, GeocodeSearch.Amap));
                return address == null || string.IsNullOrWhiteSpace(address.FormatAddress)
                    ? (AMapFeatureTestOutcome.NoResult, "AMap returned no address.")
                    : (AMapFeatureTestOutcome.Works,
                        $"{address.FormatAddress} ({address.Province} / {address.City} / {address.District}); " +
                        $"{address.Pois?.Count ?? 0} nearby POI(s). Input: panda base south gate test point.");
            }),
            ("Input tips (autocomplete)", () =>
            {
                var tips = new Inputtips(context, new InputtipsQuery("春熙路", Chengdu)).RequestInputtips();
                return Describe(tips?.Count ?? 0, () =>
                    $"{tips!.Count} tip(s), e.g. " + string.Join("; ", tips.Take(3).Select(t => $"{t.Name} {Format(t.Point)}")));
            }),
            ("Driving route", () =>
            {
                var result = new RouteSearch(context).CalculateDriveRoute(
                    new RouteSearch.DriveRouteQuery(new RouteSearch.FromAndTo(panda, eastStation),
                        RouteSearch.DrivingDefault, null, null, string.Empty));
                return DescribeRoute(result?.Paths?.FirstOrDefault()?.Distance, result?.Paths?.FirstOrDefault()?.Duration,
                    "panda base → 成都东站");
            }),
            ("Walking route", () =>
            {
                var result = new RouteSearch(context).CalculateWalkRoute(
                    new RouteSearch.WalkRouteQuery(new RouteSearch.FromAndTo(plaza, baoshifu)));
                return DescribeRoute(result?.Paths?.FirstOrDefault()?.Distance, result?.Paths?.FirstOrDefault()?.Duration,
                    "成都中环广场 → 鲍师傅糕点(春熙路店)");
            }),
            ("Cycling route", () =>
            {
                var result = new RouteSearch(context).CalculateRideRoute(
                    new RouteSearch.RideRouteQuery(new RouteSearch.FromAndTo(plaza, eastStation)));
                return DescribeRoute(result?.Paths?.FirstOrDefault()?.Distance, result?.Paths?.FirstOrDefault()?.Duration,
                    "成都中环广场 → 成都东站");
            }),
            ("Public transit route", () =>
            {
                var result = new RouteSearch(context).CalculateBusRoute(
                    new RouteSearch.BusRouteQuery(new RouteSearch.FromAndTo(panda, eastStation),
                        RouteSearch.BusDefault, Chengdu, 0));
                var path = result?.Paths?.FirstOrDefault();
                var outcome = DescribeRoute(path?.Distance, path?.Duration, "panda base → 成都东站");
                return path == null
                    ? outcome
                    : (outcome.Item1, outcome.Item2 + string.Create(CultureInfo.InvariantCulture,
                        $"; {result!.Paths!.Count} option(s), cost ¥{path.Cost:0.#}"));
            }),
            ("District search", () =>
            {
                var search = new DistrictSearch(context)
                {
                    Query = new DistrictSearchQuery { Keywords = Chengdu, ShowChild = true }
                };
                var result = search.SearchDistrict();
                var error = result?.AMapException;
                if (error != null && error.ErrorCode != 1000)
                {
                    throw error;
                }

                var district = result?.District?.FirstOrDefault();
                return district == null
                    ? (AMapFeatureTestOutcome.NoResult, "AMap returned no district.")
                    : (AMapFeatureTestOutcome.Works,
                        $"{district.Name} (adcode {district.Adcode}, level {district.Level}) centre {Format(district.Center)}, " +
                        $"{district.SubDistrict?.Count ?? 0} sub-district(s)");
            }),
            ("Weather (live)", () => SearchLiveWeather(context, cancellationToken)),
            ("POI search vs the 8 test locations", () => CompareTestLocations(context, cancellationToken)),
        };

        var results = new List<AMapFeatureTestResult>();
        foreach (var (feature, body) in tests)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = RunOne(feature, body);
            results.Add(result);
            progress?.Report(result);
        }

        return results;
    }

    private static AMapFeatureTestResult RunOne(string feature, Func<(AMapFeatureTestOutcome, string)> body)
    {
        var stopwatch = Stopwatch.StartNew();
        AMapFeatureTestResult result;
        try
        {
            var (outcome, detail) = body();
            result = new AMapFeatureTestResult
            {
                Feature = feature,
                Outcome = outcome,
                ErrorCode = outcome is AMapFeatureTestOutcome.Works or AMapFeatureTestOutcome.NoResult ? 1000 : null,
                Detail = detail,
                Duration = stopwatch.Elapsed
            };
        }
        catch (AMapException ex)
        {
            result = FromAMapError(feature, ex.ErrorCode, ex.ErrorMessage, ex.ErrorType, stopwatch.Elapsed);
        }
        catch (AMapCallbackErrorException ex)
        {
            result = FromAMapError(feature, ex.Code, "returned by the result callback", null, stopwatch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Java.Lang.Throwable ex)
        {
            result = new AMapFeatureTestResult
            {
                Feature = feature,
                Outcome = AMapFeatureTestOutcome.Failed,
                Detail = $"{ex.GetType().Name}: {ex.Message}",
                Duration = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            result = new AMapFeatureTestResult
            {
                Feature = feature,
                Outcome = AMapFeatureTestOutcome.Failed,
                Detail = $"{ex.GetType().Name}: {ex.Message}",
                Duration = stopwatch.Elapsed
            };
        }

        AndroidLog.Info(LogTag, $"{result.Feature} | {result.OutcomeText} | {result.DurationText} | {result.Detail}");
        return result;
    }

    private static AMapFeatureTestResult FromAMapError(
        string feature, int code, string? message, string? type, TimeSpan duration)
    {
        var refused = RefusalMeanings.TryGetValue(code, out var meaning);
        var detail = $"AMap error {code}: {message}" +
                     (refused ? $" — {meaning}" : string.Empty) +
                     (string.IsNullOrEmpty(type) ? string.Empty : $" [{type}]");

        return new AMapFeatureTestResult
        {
            Feature = feature,
            Outcome = refused ? AMapFeatureTestOutcome.Refused : AMapFeatureTestOutcome.Failed,
            ErrorCode = code,
            Detail = detail,
            Duration = duration
        };
    }

    private static List<PoiItem> SearchPoi(global::Android.Content.Context context, string keyword, string city, string language)
    {
        var query = new PoiSearch.Query(keyword, string.Empty, city) { PageSize = 5, PageNum = 1 };
        query.SetQueryLanguage(language);
        var result = new PoiSearch(context, query).SearchPOI();
        return result?.Pois?.Where(p => p != null).ToList() ?? new List<PoiItem>();
    }

    private static (AMapFeatureTestOutcome, string) SearchLiveWeather(
        global::Android.Content.Context context,
        CancellationToken cancellationToken)
    {
        // WeatherSearch has no synchronous call: wait for the listener, with a timeout.
        var completion = new TaskCompletionSource<(LocalWeatherLiveResult? Result, int Code)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var search = new WeatherSearch(context)
        {
            Query = new WeatherSearchQuery(Chengdu, WeatherSearchQuery.WeatherTypeLive)
        };
        search.WeatherLiveSearched += (_, e) => completion.TrySetResult((e.P0, e.P1));
        search.SearchWeatherAsyn();

        if (!completion.Task.Wait(TimeSpan.FromSeconds(20), cancellationToken))
        {
            return (AMapFeatureTestOutcome.Failed, "No weather callback within 20 s.");
        }

        var (result, code) = completion.Task.Result;
        if (code != 1000)
        {
            throw new AMapCallbackErrorException(code);
        }

        var live = result?.LiveResult;
        return live == null
            ? (AMapFeatureTestOutcome.NoResult, "AMap returned no live weather.")
            : (AMapFeatureTestOutcome.Works,
                $"{live.City} (adcode {live.AdCode}): {live.Weather}, {live.Temperature} °C, humidity {live.Humidity}%, " +
                $"wind {live.WindDirection} {live.WindPower}, reported {live.ReportTime}");
    }

    private static (AMapFeatureTestOutcome, string) CompareTestLocations(
        global::Android.Content.Context context,
        CancellationToken cancellationToken)
    {
        var lines = new List<string>();
        var found = 0;
        AMapException? firstError = null;

        for (var i = 0; i < TestLocations.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var location = TestLocations[i];
            try
            {
                var top = SearchPoi(context, location.Chinese, string.Empty, "zh-CN").FirstOrDefault();
                if (top?.LatLonPoint == null)
                {
                    lines.Add($"{i + 1}. {location.Chinese}: no result");
                    continue;
                }

                found++;
                var metres = DistanceMetres(top.LatLonPoint, Point(i));
                lines.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{i + 1}. {location.Chinese}: top result {top.Title} at {Format(top.LatLonPoint)}, {metres:0} m from the supplied point"));
            }
            catch (AMapException ex)
            {
                firstError ??= ex;
                lines.Add($"{i + 1}. {location.Chinese}: AMap error {ex.ErrorCode}");
            }
        }

        if (found == 0 && firstError != null)
        {
            throw firstError;
        }

        var outcome = found == 0 ? AMapFeatureTestOutcome.NoResult : AMapFeatureTestOutcome.Works;
        return (outcome,
            $"{found} of {TestLocations.Length} found (distances are to the supplied, unverified points):\n" +
            string.Join("\n", lines));
    }

    private static (AMapFeatureTestOutcome, string) Describe(int count, Func<string> describeFirst) =>
        count == 0
            ? (AMapFeatureTestOutcome.NoResult, "AMap returned no result.")
            : (AMapFeatureTestOutcome.Works, describeFirst());

    private static (AMapFeatureTestOutcome, string) DescribeRoute(float? distanceMetres, long? durationSeconds, string label) =>
        distanceMetres == null
            ? (AMapFeatureTestOutcome.NoResult, $"AMap returned no route ({label}).")
            : (AMapFeatureTestOutcome.Works, string.Create(CultureInfo.InvariantCulture,
                $"{label}: {distanceMetres / 1000.0:0.0} km, {durationSeconds / 60.0:0} min"));

    private static string DescribePoi(PoiItem item, LatLonPoint reference) =>
        $"{item.Title} — {item.Snippet} ({item.CityName}, adcode {item.AdCode}, ID {item.PoiId}) at {Format(item.LatLonPoint)}" +
        DistanceText(item.LatLonPoint, reference, "成都东站 test point");

    private static string DistanceText(LatLonPoint? point, LatLonPoint reference, string label) =>
        point == null
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"; {DistanceMetres(point, reference):0} m from the {label}");

    private static LatLonPoint Point(int index) => new(TestLocations[index].Lat, TestLocations[index].Lon);

    private static string Format(LatLonPoint? point) =>
        point == null
            ? "(no coordinate)"
            : string.Create(CultureInfo.InvariantCulture, $"{point.Latitude:0.000000}, {point.Longitude:0.000000}");

    /// <summary>Great-circle distance in metres (haversine, mean Earth radius); same datum assumed.</summary>
    private static double DistanceMetres(LatLonPoint a, LatLonPoint b)
    {
        const double earthRadiusMetres = 6371008.8;
        static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLon = ToRadians(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * earthRadiusMetres * Math.Asin(Math.Min(1.0, Math.Sqrt(h)));
    }

    /// <summary>An AMap result code delivered through a listener callback instead of an exception.</summary>
    private sealed class AMapCallbackErrorException(int code) : Exception($"AMap callback code {code}")
    {
        public int Code { get; } = code;
    }
}
