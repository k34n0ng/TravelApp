using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Optional status note from the most recent search (for example an unavailable local provider
/// while other results are still shown). Safe to display; never contains credentials.
/// </summary>
public interface IDestinationSearchNotice
{
    string? LastNotice { get; }
}

/// <summary>
/// Automatic destination search: Google Places discovers the destination and its country first;
/// only then is the destination's local search provider used. Independent of the map display
/// provider, which is chosen per selected result.
/// </summary>
/// <remarks>
/// <para>
/// Sequence: (1) Google Places discovery. A Google failure or zero results ends the search and is
/// reported as such; it is never treated as a sign that the destination is in mainland China, and
/// no local provider is called. (2) The country of the top Google result (structured address
/// component, ISO 3166-1 alpha-2) selects the local provider: CN → AMap POI search, KR → NAVER
/// place search, anything else → no local search. A top result without a country gets no local
/// search. (3) The local provider runs only after (2).
/// </para>
/// <para>
/// Every returned place carries <see cref="MapPlace.SearchSource"/>: the provider whose search
/// produced it. Local-provider results replace Google's results for their country. When AMap
/// (mainland China) or NAVER (South Korea) is unavailable, not permitted, fails or finds nothing,
/// Google's results are kept as an explicit Google Places fallback (still SearchSource = Google,
/// shown on Google Maps by the page) and the reason is reported. Google data is never relabelled.
/// </para>
/// </remarks>
public sealed class RoutedDestinationSearchService : IDestinationSearchService, IDestinationSearchNotice
{
    private readonly GooglePlacesDestinationSearchService _google;
    private readonly AMapDestinationSearchService _aMap;
    private readonly NaverPlaceSearchService _naver;
    private readonly IMapProviderResolver _resolver;
    private readonly IMapPrivacyConsentService _consent;
    private readonly IAMapAvailability _aMapAvailability;

    public RoutedDestinationSearchService(
        GooglePlacesDestinationSearchService google,
        AMapDestinationSearchService aMap,
        NaverPlaceSearchService naver,
        IMapProviderResolver resolver,
        IMapPrivacyConsentService consent,
        IAMapAvailability aMapAvailability)
    {
        _google = google;
        _aMap = aMap;
        _naver = naver;
        _resolver = resolver;
        _consent = consent;
        _aMapAvailability = aMapAvailability;
    }

    public string? LastNotice { get; private set; }

    public async Task<IReadOnlyList<MapPlace>> SearchAsync(
        MapSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        LastNotice = null;

        // (1) Discovery: Google Places only. No local provider runs before the country is known.
        IReadOnlyList<MapPlace> discovered;
        try
        {
            discovered = await _google.SearchAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DestinationSearchNotConfiguredException ex)
        {
            throw new DestinationSearchNotConfiguredException(
                $"Google Places discovery is not configured: {ex.Message} No local provider search was performed.");
        }
        catch (DestinationSearchException ex)
        {
            throw new DestinationSearchException(
                $"Google Places discovery failed: {ex.Message} No local provider search was performed.");
        }

        foreach (var place in discovered)
        {
            place.SearchSource = MapProviderType.Google;
        }

        if (discovered.Count == 0)
        {
            LastNotice = "Google Places returned no results. No local provider search was performed.";
            return Array.Empty<MapPlace>();
        }

        var notices = new List<string>();

        // (2) Destination country: the top Google result's structured country component. Never guessed.
        var topCountry = discovered[0].CountryCode;
        var countries = discovered
            .Select(p => p.CountryCode ?? "unknown")
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (countries.Count > 1)
        {
            notices.Add(
                $"Google Places results are in several countries ({string.Join(", ", countries)}); " +
                $"local search used the top result's country ({topCountry ?? "unknown"}).");
        }

        // (3) Local provider for the destination country, only after discovery.
        var localPlaces = new List<MapPlace>();
        var localFailed = false;
        MapProviderType? localProvider = null;

        if (topCountry == null)
        {
            notices.Add("The top Google Places result has no country, so no local provider search was performed.");
        }
        else
        {
            switch (_resolver.ResolveProviderType(topCountry))
            {
                case MapProviderType.AMap:
                    localProvider = MapProviderType.AMap;
                    (localPlaces, localFailed) = await SearchAMapAsync(request, notices, cancellationToken);
                    break;

                case MapProviderType.Naver:
                    localProvider = MapProviderType.Naver;
                    (localPlaces, localFailed) = await SearchNaverAsync(request, discovered[0], notices, cancellationToken);
                    break;
            }
        }

        // Google results are replaced only when the local provider produced results: mainland
        // China by AMap, South Korea by NAVER. Otherwise they stay as an explicit Google Places
        // fallback (SearchSource = Google), which the page shows on Google Maps.
        var naverSucceeded = localProvider == MapProviderType.Naver && localPlaces.Count > 0;
        var aMapSucceeded = localProvider == MapProviderType.AMap && localPlaces.Count > 0;
        var googlePlaces = Deduplicate(discovered.Where(p =>
            !(aMapSucceeded && IsMainlandChina(p)) && !(naverSucceeded && IsSouthKorea(p))));

        if (localProvider == MapProviderType.AMap && !aMapSucceeded && googlePlaces.Any(IsMainlandChina))
        {
            notices.Add(
                "Google Places fallback: AMap did not provide a result, so the mainland-China " +
                "result shown is from Google Places, on Google Maps.");
        }

        if (localProvider == MapProviderType.Naver && !naverSucceeded && googlePlaces.Any(IsSouthKorea))
        {
            notices.Add(
                "Google Places fallback: NAVER did not provide a result, so the South Korea " +
                "result shown is from Google Places, on Google Maps.");
        }

        var notice = notices.Count == 0 ? null : string.Join(" ", notices);
        var merged = localPlaces.Concat(googlePlaces).ToList();

        if (merged.Count == 0)
        {
            // Nothing to show: report the reason instead of a bare "No results found".
            var reason = notice ?? "No results to show for this search.";
            if (localFailed)
            {
                // The local provider returned an error (shown as a failed search).
                throw new DestinationSearchException(reason);
            }

            // Local provider unavailable, not permitted, or no match.
            throw new DestinationSearchNotConfiguredException(reason);
        }

        LastNotice = notice;
        return merged;
    }

    /// <summary>AMap POI search for a destination Google identified as mainland China.</summary>
    private async Task<(List<MapPlace> Places, bool Failed)> SearchAMapAsync(
        MapSearchRequest request,
        List<string> notices,
        CancellationToken cancellationToken)
    {
        // Map-only restriction: AMap POI search is never invoked (no consent prompt either).
        if (!AMapCapabilities.PoiSearchEnabled)
        {
            notices.Add($"Mainland-China search (AMap) was not performed. {AMapCapabilities.PoiSearchDisabledMessage}");
            return (new List<MapPlace>(), false);
        }

        if (!_aMapAvailability.IsSearchSupported)
        {
            notices.Add("Mainland-China search (AMap) is not available: it needs Android and a configured AMap key.");
            return (new List<MapPlace>(), false);
        }

        // Explicit search: ask again even after an earlier decline (unchanged consent behaviour).
        if (!await _consent.RequestAMapConsentAsync(askAgainIfDeclined: true))
        {
            notices.Add("Mainland-China search (AMap) was not performed: AMap permission was declined. Search again to reconsider.");
            return (new List<MapPlace>(), false);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var (places, error, notConfigured) = await Capture(
            () => _aMap.SearchAsync(request, cancellationToken),
            cancellationToken);
        if (error != null)
        {
            notices.Add(notConfigured
                ? $"Mainland-China search (AMap) is not available: {error}"
                : $"Mainland-China search (AMap) failed: {error}");
            return (new List<MapPlace>(), !notConfigured);
        }

        // Mainland China from AMap only; AMap's HK/MO/TW results are left to Google.
        var result = Deduplicate(places.Where(IsMainlandChina));
        foreach (var place in result)
        {
            place.SearchSource = MapProviderType.AMap;
        }

        if (result.Count == 0)
        {
            notices.Add("AMap returned no mainland-China match for this search.");
        }

        return (result, false);
    }

    /// <summary>
    /// NAVER Local Search results farther than this from the Google Places destination are not
    /// treated as matches (NAVER matches keywords, so it also returns same-name businesses elsewhere).
    /// </summary>
    private const double NaverRelevanceRadiusKm = 3.0;

    /// <summary>
    /// NAVER Local Search for a destination Google identified as South Korea, with the user's
    /// original query. Google's top result is used only as context for relevance: NAVER results
    /// are kept when they lie within <see cref="NaverRelevanceRadiusKm"/> of it and are ordered by
    /// distance, so the nearest NAVER place is selected first. NAVER's own name, address and
    /// coordinates are never replaced with Google's.
    /// </summary>
    private async Task<(List<MapPlace> Places, bool Failed)> SearchNaverAsync(
        MapSearchRequest request,
        MapPlace googleDestination,
        List<string> notices,
        CancellationToken cancellationToken)
    {
        var (places, error, notConfigured) = await Capture(
            () => _naver.SearchAsync(request, cancellationToken),
            cancellationToken);
        if (error != null)
        {
            notices.Add(notConfigured
                ? $"South Korea search (NAVER) is not available: {error}"
                : $"South Korea search (NAVER) failed: {error}");
            return (new List<MapPlace>(), !notConfigured);
        }

        var candidates = Deduplicate(places.Where(p => IsSouthKorea(p) && p.Location != null));
        if (candidates.Count == 0)
        {
            notices.Add("NAVER returned no South Korea match for this search.");
            return (new List<MapPlace>(), false);
        }

        var anchor = googleDestination.Location;
        if (anchor == null)
        {
            // Should not happen (Google results without coordinates are dropped), but never guess.
            notices.Add("NAVER results could not be checked against the Google Places destination, so they were not used.");
            return (new List<MapPlace>(), false);
        }

        var result = candidates
            .Select(p => (Place: p, Km: DistanceKm(anchor, p.Location!)))
            .Where(x => x.Km <= NaverRelevanceRadiusKm)
            .OrderBy(x => x.Km)
            .Select(x => x.Place)
            .ToList();

        if (result.Count == 0)
        {
            notices.Add(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"NAVER returned {candidates.Count} result(s), but none within {NaverRelevanceRadiusKm:0.#} km of the Google Places destination, so they were not used."));
            return (new List<MapPlace>(), false);
        }

        foreach (var place in result)
        {
            place.SearchSource = MapProviderType.Naver;
        }

        var omitted = candidates.Count - result.Count;
        if (omitted > 0)
        {
            notices.Add(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{omitted} NAVER result(s) more than {NaverRelevanceRadiusKm:0.#} km from the Google Places destination were not shown."));
        }

        return (result, false);
    }

    /// <summary>Great-circle distance in kilometres (haversine, mean Earth radius).</summary>
    private static double DistanceKm(GeoCoordinate a, GeoCoordinate b)
    {
        const double earthRadiusKm = 6371.0088;
        static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLng = ToRadians(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) *
                Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 2 * earthRadiusKm * Math.Asin(Math.Min(1.0, Math.Sqrt(h)));
    }

    private bool IsMainlandChina(MapPlace place) =>
        _resolver.ResolveProviderType(place.CountryCode) == MapProviderType.AMap;

    private bool IsSouthKorea(MapPlace place) =>
        _resolver.ResolveProviderType(place.CountryCode) == MapProviderType.Naver;

    /// <summary>
    /// Removes duplicates within one provider: by provider POI ID when present, otherwise by
    /// name, address and coordinates together (never by name alone).
    /// </summary>
    private static List<MapPlace> Deduplicate(IEnumerable<MapPlace> places)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<MapPlace>();
        foreach (var place in places)
        {
            var key = !string.IsNullOrEmpty(place.ProviderPlaceId)
                ? "id:" + place.ProviderPlaceId
                : string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"{place.Name}|{place.Address}|{place.Location?.Latitude:F5},{place.Location?.Longitude:F5}");

            if (seen.Add(key))
            {
                result.Add(place);
            }
        }

        return result;
    }

    /// <summary>
    /// Runs a local-provider search, capturing provider errors as safe messages so the caller can
    /// report them distinctly: not configured/unavailable versus failed. The search is started
    /// inside the try block, so synchronous throws are captured too. Cancellation of this search
    /// is rethrown so superseded searches stop.
    /// </summary>
    private static async Task<(IReadOnlyList<MapPlace> Places, string? Error, bool NotConfigured)> Capture(
        Func<Task<IReadOnlyList<MapPlace>>> search,
        CancellationToken cancellationToken)
    {
        try
        {
            return (await search(), null, false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DestinationSearchNotConfiguredException ex)
        {
            return (Array.Empty<MapPlace>(), ex.Message, true);
        }
        catch (DestinationSearchException ex)
        {
            return (Array.Empty<MapPlace>(), ex.Message, false);
        }
    }
}
