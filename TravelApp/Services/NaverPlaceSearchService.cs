using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// South Korea place search through NAVER API HUB Local Search
/// (GET https://naverapihub.apigw.ntruss.com/search/v1/local, NAVER Cloud Platform API guide
/// "지역 검색 결과 조회"). Called only by <see cref="RoutedDestinationSearchService"/> after Google
/// Places has identified a South Korea (KR) destination. Returns only NAVER's own data; it never
/// relabels results from another provider.
/// </summary>
/// <remarks>
/// <para>
/// Credentials: the API HUB application's Client ID and Client Secret, sent only as the
/// X-NCP-APIGW-API-KEY-ID and X-NCP-APIGW-API-KEY headers and never logged. They are separate from
/// the NAVER Maps SDK client ID. PROTOTYPE ONLY: the Client Secret is read from the app, which is
/// available only in builds that opt in (see <see cref="INaverApiHubCredentialProvider"/>);
/// production must move this request behind a backend.
/// </para>
/// <para>
/// Coordinates: <c>mapx</c> (longitude) and <c>mapy</c> (latitude) are JSON strings documented as
/// WGS-84. The live responses are integers equal to degrees × 10^7 (Stage 16A); this scale is not
/// stated in the documentation and was validated against independent landmark coordinates
/// (Gyeongbokgung, Seoul Station). Values in any other form are rejected rather than guessed.
/// </para>
/// </remarks>
public sealed class NaverPlaceSearchService : IDestinationSearchService
{
    private const string LocalSearchEndpoint = "https://naverapihub.apigw.ntruss.com/search/v1/local";

    /// <summary>Documented maximum for <c>display</c> (1–5).</summary>
    private const int MaxDisplay = 5;

    /// <summary>Observed scale of <c>mapx</c>/<c>mapy</c>: WGS-84 degrees × 10^7.</summary>
    private const double CoordinateScale = 10_000_000d;

    internal const string NotConfiguredMessage =
        "NAVER Local Search is not configured in this build (NAVER API HUB credentials are not included).";

    private const string AuthenticationFailedMessage =
        "NAVER Local Search authentication failed earlier in this session, so it was not called again.";

    private static readonly Regex HtmlTag = new("<[^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly INaverApiHubCredentialProvider _credentialProvider;
    private readonly HttpClient _httpClient;

    // Set after an authentication failure so the same credentials are not retried on every search.
    private volatile bool _authenticationFailed;

    public NaverPlaceSearchService(INaverApiHubCredentialProvider credentialProvider)
    {
        _credentialProvider = credentialProvider;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    public async Task<IReadOnlyList<MapPlace>> SearchAsync(
        MapSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var credentials = _credentialProvider.GetCredentials();
        if (credentials == null)
        {
            throw new DestinationSearchNotConfiguredException(NotConfiguredMessage);
        }

        if (_authenticationFailed)
        {
            throw new DestinationSearchException(AuthenticationFailedMessage);
        }

        var query = request.Query?.Trim();
        if (string.IsNullOrEmpty(query))
        {
            return Array.Empty<MapPlace>();
        }

        var display = Math.Clamp(request.MaxResults, 1, MaxDisplay);
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{LocalSearchEndpoint}?query={Uri.EscapeDataString(query)}&display={display}&start=1&sort=random&format=json");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, url);
        httpRequest.Headers.TryAddWithoutValidation("X-NCP-APIGW-API-KEY-ID", credentials.ClientId);
        httpRequest.Headers.TryAddWithoutValidation("X-NCP-APIGW-API-KEY", credentials.ClientSecret);

        var body = await SendAsync(httpRequest, cancellationToken);
        return ParsePlaces(body);
    }

    private async Task<string> SendAsync(HttpRequestMessage httpRequest, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var statusCode = (int)response.StatusCode;

            if (response.IsSuccessStatusCode)
            {
                return body;
            }

            // Error codes only (for example SE01 or the API gateway's "200"); never request details.
            var errorCode = TryReadErrorCode(body);
            var suffix = errorCode != null ? " " + errorCode : string.Empty;
            Debug.WriteLine($"NaverPlaceSearchService: HTTP {statusCode}{suffix}");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                _authenticationFailed = true;
                throw new DestinationSearchException($"NAVER Local Search authentication failed (401{suffix}).");
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new DestinationSearchException("NAVER Local Search daily quota was exceeded (429).");
            }

            throw new DestinationSearchException($"NAVER Local Search request failed ({statusCode}{suffix}).");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout surfaces as cancellation; report it as a failure, not a user cancel.
            throw new DestinationSearchException("NAVER Local Search request timed out.");
        }
        catch (HttpRequestException ex)
        {
            throw new DestinationSearchException(
                ex.StatusCode is { } statusCode
                    ? $"NAVER Local Search request failed ({(int)statusCode})."
                    : "NAVER Local Search request failed. Check the network connection.");
        }
    }

    /// <summary>
    /// Reads the error code from either documented error shape: the API gateway's
    /// <c>{"error":{"errorCode":...}}</c> or the Search API's flat <c>{"errorCode":...}</c>.
    /// </summary>
    private static string? TryReadErrorCode(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
            {
                return GetString(error, "errorCode");
            }

            return GetString(root, "errorCode");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlyList<MapPlace> ParsePlaces(string body)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new DestinationSearchException("NAVER Local Search returned malformed JSON.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("items", out var items) ||
                items.ValueKind != JsonValueKind.Array)
            {
                throw new DestinationSearchException("NAVER Local Search returned an unexpected response.");
            }

            var results = new List<MapPlace>();
            var skipped = 0;
            foreach (var item in items.EnumerateArray())
            {
                var place = TryParsePlace(item);
                if (place != null)
                {
                    results.Add(place);
                }
                else
                {
                    skipped++;
                }
            }

            if (skipped > 0)
            {
                Debug.WriteLine($"NaverPlaceSearchService: skipped {skipped} item(s) without a name or usable coordinates.");
            }

            return results;
        }
    }

    private static MapPlace? TryParsePlace(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var name = CleanText(GetString(item, "title"));
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var location = TryParseLocation(item);
        if (location == null)
        {
            return null;
        }

        var roadAddress = CleanText(GetString(item, "roadAddress"));
        var lotAddress = CleanText(GetString(item, "address"));
        var category = CleanText(GetString(item, "category"));

        // Only NAVER's own fields. NAVER Local Search returns no place ID, rating or telephone
        // (telephone is documented as always empty), so none is set. Its link is the business's
        // website, not a map link, so it is not stored as MapDeepLink.
        return new MapPlace
        {
            Name = name,
            // Road-name address preferred for display; lot-number (jibun) address as fallback.
            Address = !string.IsNullOrEmpty(roadAddress) ? roadAddress : lotAddress,
            LocalAddress = !string.IsNullOrEmpty(roadAddress) && !string.IsNullOrEmpty(lotAddress) &&
                           !string.Equals(roadAddress, lotAddress, StringComparison.Ordinal)
                ? lotAddress
                : null,
            // NAVER Local Search is South Korea's domestic directory, and TryParseLocation accepts
            // only coordinates inside South Korea's extent.
            CountryCode = "KR",
            Category = string.IsNullOrEmpty(category) ? null : category,
            Location = location,
            CoordinateSystem = CoordinateSystem.Wgs84,
            Provider = MapProviderType.Naver,
            SearchSource = MapProviderType.Naver
        };
    }

    /// <summary>
    /// Parses <c>mapx</c> (longitude) and <c>mapy</c> (latitude): strings of digits equal to WGS-84
    /// degrees × 10^7. Anything else, or a position outside South Korea's approximate extent, is
    /// rejected so that a wrongly interpreted coordinate is never drawn.
    /// </summary>
    private static GeoCoordinate? TryParseLocation(JsonElement item)
    {
        if (!TryParseScaled(GetString(item, "mapx"), out var longitude) ||
            !TryParseScaled(GetString(item, "mapy"), out var latitude))
        {
            return null;
        }

        // South Korea, including Jeju, Ulleungdo and Dokdo (generous bounds).
        if (latitude < 33.0 || latitude > 38.7 || longitude < 124.5 || longitude > 132.0)
        {
            return null;
        }

        return new GeoCoordinate(latitude, longitude);
    }

    private static bool TryParseScaled(string? value, out double degrees)
    {
        degrees = 0;
        if (string.IsNullOrEmpty(value) || !value.All(char.IsAsciiDigit) ||
            !long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var raw))
        {
            return false;
        }

        degrees = raw / CoordinateScale;
        return true;
    }

    /// <summary>Removes HTML markup (for example the &lt;b&gt; highlight tags) and decodes entities.</summary>
    private static string CleanText(string? value) =>
        string.IsNullOrEmpty(value)
            ? string.Empty
            : WebUtility.HtmlDecode(HtmlTag.Replace(value, string.Empty)).Trim();

    private static string? GetString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
