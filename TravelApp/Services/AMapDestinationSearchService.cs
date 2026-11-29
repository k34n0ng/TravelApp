using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Mainland-China POI search with the AMap Overseas Android SDK (PoiSearch), using the
/// registered Android SDK key from the manifest. Results keep AMap's POI ID, Chinese/local
/// name, address and AMap-native coordinates (<see cref="CoordinateSystem.Gcj02"/>).
/// Platform parts live under Platforms/; other platforms report AMap search as unavailable.
/// </summary>
/// <remarks>
/// Requires AMap privacy consent (IMapPrivacyConsentService). Never falls back to another
/// provider: failures surface as <see cref="DestinationSearchException"/>.
/// </remarks>
public sealed partial class AMapDestinationSearchService : IDestinationSearchService
{
    private readonly IMapPrivacyConsentService _consent;

    public AMapDestinationSearchService(IMapPrivacyConsentService consent)
    {
        _consent = consent;
    }

    public async Task<IReadOnlyList<MapPlace>> SearchAsync(
        MapSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        // Map-only restriction: refuse at the entry point, before consent or any SDK call.
        if (!AMapCapabilities.PoiSearchEnabled)
        {
            throw new DestinationSearchNotConfiguredException(AMapCapabilities.PoiSearchDisabledMessage);
        }

        var query = request.Query?.Trim();
        if (string.IsNullOrEmpty(query))
        {
            return Array.Empty<MapPlace>();
        }

        if (!await _consent.RequestAMapConsentAsync())
        {
            throw new DestinationSearchNotConfiguredException(
                "AMap search for mainland China needs your permission. Allow AMap to search mainland-China places.");
        }

        Task<IReadOnlyList<MapPlace>>? search = null;
        SearchPlatform(query, Math.Clamp(request.MaxResults, 1, 20), cancellationToken, ref search);

        if (search == null)
        {
            throw new DestinationSearchNotConfiguredException("AMap search is available on Android only.");
        }

        return await search;
    }

    partial void SearchPlatform(
        string query,
        int pageSize,
        CancellationToken cancellationToken,
        ref Task<IReadOnlyList<MapPlace>>? search);

    /// <summary>True when the text contains Chinese (Han) characters.</summary>
    internal static bool ContainsHan(string text)
    {
        foreach (var c in text)
        {
            if ((c >= '一' && c <= '鿿') || (c >= '㐀' && c <= '䶿'))
            {
                return true;
            }
        }

        return false;
    }
}
