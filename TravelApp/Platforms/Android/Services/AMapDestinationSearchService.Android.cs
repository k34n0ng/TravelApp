using System.Diagnostics;
using Com.Amap.Api.Services.Core;
using Com.Amap.Api.Services.Poisearch;
using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Android part: keyword POI search via AMap PoiSearch (blocking SearchPOI on a worker thread).
/// English queries are searched in English and, when possible, enriched with the Chinese names
/// and addresses of the same POI IDs from a Chinese-language search. Nothing is invented.
/// </summary>
public sealed partial class AMapDestinationSearchService
{
    private const string LanguageEnglish = "en";
    private const string LanguageChinese = "zh-CN";

    partial void SearchPlatform(
        string query,
        int pageSize,
        CancellationToken cancellationToken,
        ref Task<IReadOnlyList<MapPlace>>? search)
    {
        search = Task.Run(() => Search(query, pageSize, cancellationToken), cancellationToken);
    }

    private static IReadOnlyList<MapPlace> Search(string query, int pageSize, CancellationToken cancellationToken)
    {
        var context = global::Android.App.Application.Context;

        // Required by the AMap Search SDK before constructing PoiSearch; consent was obtained by the caller.
        ServiceSettings.UpdatePrivacyShow(context, true, true);
        ServiceSettings.UpdatePrivacyAgree(context, true);

        var isChineseQuery = ContainsHan(query);
        var primary = RunQuery(context, query, pageSize, isChineseQuery ? LanguageChinese : LanguageEnglish);
        cancellationToken.ThrowIfCancellationRequested();

        // Chinese names/addresses for English queries, matched by POI ID only.
        Dictionary<string, PoiItem>? chinese = null;
        if (!isChineseQuery && primary.Count > 0)
        {
            try
            {
                chinese = RunQuery(context, query, pageSize, LanguageChinese)
                    .Where(p => !string.IsNullOrEmpty(p.PoiId))
                    .GroupBy(p => p.PoiId!)
                    .ToDictionary(g => g.Key, g => g.First());
            }
            catch (DestinationSearchException)
            {
                // Enrichment is optional; the primary result stands.
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        var places = new List<MapPlace>();
        foreach (var item in primary)
        {
            var place = ToMapPlace(item, isChineseQuery, chinese);
            if (place != null)
            {
                places.Add(place);
            }
        }

        return places;
    }

    private static List<PoiItem> RunQuery(global::Android.Content.Context context, string query, int pageSize, string language)
    {
        try
        {
            var poiQuery = new PoiSearch.Query(query, string.Empty, string.Empty)
            {
                PageSize = pageSize,
                PageNum = 1,
            };
            poiQuery.SetQueryLanguage(language);

            var poiSearch = new PoiSearch(context, poiQuery);
            var result = poiSearch.SearchPOI();
            return result?.Pois?.Where(p => p != null).ToList() ?? new List<PoiItem>();
        }
        catch (AMapException ex)
        {
            Debug.WriteLine($"AMapDestinationSearchService: AMap error {ex.ErrorCode}: {ex.ErrorMessage}");
            // TEMPORARY (AMap full-capability test): Debug output is not in Release builds; log to logcat.
            global::Android.Util.Log.Warn("MerbyteAMapTest", $"Live Map Search POI ({language}) | AMap error {ex.ErrorCode}: {ex.ErrorMessage}");
            throw new DestinationSearchException($"AMap search failed (error {ex.ErrorCode}: {ex.ErrorMessage}).");
        }
        catch (Java.Lang.Exception ex)
        {
            Debug.WriteLine($"AMapDestinationSearchService: {ex.GetType().Name}");
            throw new DestinationSearchException("AMap search failed.");
        }
    }

    private static MapPlace? ToMapPlace(PoiItem item, bool isChineseQuery, Dictionary<string, PoiItem>? chinese)
    {
        var point = item.LatLonPoint;
        var title = item.Title?.Trim();
        if (point == null || string.IsNullOrEmpty(title) ||
            !double.IsFinite(point.Latitude) || !double.IsFinite(point.Longitude) ||
            point.Latitude is < -90 or > 90 || point.Longitude is < -180 or > 180)
        {
            return null;
        }

        PoiItem? local = isChineseQuery ? item : null;
        if (local == null && chinese != null && item.PoiId != null)
        {
            chinese.TryGetValue(item.PoiId, out local);
        }

        return new MapPlace
        {
            Name = title,
            LocalName = local?.Title,
            Address = item.Snippet,
            LocalAddress = local?.Snippet,
            City = item.CityName,
            CountryCode = CountryCodeFromAdCode(item.AdCode),
            Category = item.TypeDes,
            Location = new GeoCoordinate(point.Latitude, point.Longitude),
            // AMap-native coordinates, as returned by AMap PoiSearch for its own map SDK.
            CoordinateSystem = CoordinateSystem.Gcj02,
            Provider = MapProviderType.AMap,
            ProviderPlaceId = item.PoiId,
        };
    }

    // AMap administrative codes: 81xxxx Hong Kong, 82xxxx Macau, 71xxxx Taiwan; other codes are mainland China.
    private static string? CountryCodeFromAdCode(string? adCode)
    {
        if (string.IsNullOrWhiteSpace(adCode))
        {
            return null; // Unknown; not invented.
        }

        return adCode.Trim() switch
        {
            var a when a.StartsWith("81", StringComparison.Ordinal) => "HK",
            var a when a.StartsWith("82", StringComparison.Ordinal) => "MO",
            var a when a.StartsWith("71", StringComparison.Ordinal) => "TW",
            _ => "CN",
        };
    }
}
