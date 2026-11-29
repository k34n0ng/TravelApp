using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TravelApp.Models;
using TravelApp.Services;

namespace TravelApp.ViewModels
{
    public class LiveMapSearchViewModel : INotifyPropertyChanged
    {
        private const string UnsupportedProviderStatus = "Provider not supported by MapHostView";
        private const string NoResultsStatus = "No results found";
        private const string AMapUnsupportedStatus = "The AMap map is not available on this device. Showing Google Maps.";
        private const string AMapNotEnabledStatus = "The AMap map is not enabled. Showing Google Maps.";
        private const string AMapConsentPendingStatus = "The AMap map needs your permission. Showing Google Maps.";
        private const string AMapConvertedPinNotice =
            "AMap map display only: the pin is approximate, converted from Google's WGS-84 coordinates to GCJ-02 (conversion not independently verified).";

        private readonly IDestinationSearchService _destinationSearchService;
        private readonly IMapProviderResolver _mapProviderResolver;
        private readonly IAMapAvailability _aMapAvailability;
        private readonly IMapPrivacyConsentService _mapPrivacyConsent;
        private readonly ICoordinateConversionService _coordinateConversion;

        private CancellationTokenSource? _searchCts;

        private string _query = string.Empty;
        private string _status = string.Empty;
        private bool _isBusy;
        private MapPlace? _selectedResult;
        private MapProviderType? _destinationProvider;
        private MapProviderType? _renderedProvider;
        private MapPlace? _displayPlace;
        private MapPlace? _fallbackPlace;

        public string Query
        {
            get => _query;
            set
            {
                if (_query == value)
                    return;

                _query = value;
                OnPropertyChanged();
            }
        }

        public string Status
        {
            get => _status;
            private set
            {
                if (_status == value)
                    return;

                _status = value;
                OnPropertyChanged();
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (_isBusy == value)
                    return;

                _isBusy = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<MapPlace> Results { get; } = new();

        /// <summary>
        /// The result chosen from <see cref="Results"/>; the first result is selected after a search.
        /// </summary>
        public MapPlace? SelectedResult
        {
            get => _selectedResult;
            set
            {
                if (_selectedResult == value)
                    return;

                _selectedResult = value;
                OnPropertyChanged();
                ApplySelection();
            }
        }

        public string CountryText =>
            _selectedResult == null ? string.Empty : $"Country: {_selectedResult.CountryCode ?? "unknown"}";

        /// <summary>
        /// The provider whose search actually produced the selected result. Independent of the
        /// map that displays it (for example a Google Places result shown on a NAVER map).
        /// </summary>
        public string SourceText =>
            _selectedResult == null ? string.Empty : $"Search source: {DescribeSelectedSource(_selectedResult)}";

        public string ProviderText =>
            _destinationProvider is { } provider ? $"Destination map provider: {provider}" : string.Empty;

        public string RendererText =>
            _renderedProvider is { } renderer
                ? $"Map: {renderer}"
                : "Map: Google (fallback)";

        /// <summary>
        /// Place bound to MapHostView; null when the fallback Google map is shown instead.
        /// </summary>
        public MapPlace? DisplayPlace
        {
            get => _displayPlace;
            private set
            {
                if (_displayPlace == value)
                    return;

                _displayPlace = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasRenderedPlace));
                OnPropertyChanged(nameof(ShowFallbackMap));
            }
        }

        public bool HasRenderedPlace => _displayPlace != null;

        public bool ShowFallbackMap => _displayPlace == null;

        public MapPlace? FallbackPlace
        {
            get => _fallbackPlace;
            private set
            {
                if (_fallbackPlace == value)
                    return;

                _fallbackPlace = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FallbackCenter));
            }
        }

        public GeoCoordinate? FallbackCenter => FallbackPlace?.Location;

        public ICommand SearchCommand { get; }
        public Command ShowGoogleCommand { get; }
        public Command ShowNaverCommand { get; }
        public Command ShowAMapCommand { get; }

        // Search source: IDestinationSearchService (RoutedDestinationSearchService) runs Google Places
        // discovery first and then the destination country's local search; each result records its
        // actual source in MapPlace.SearchSource.
        public LiveMapSearchViewModel(
            IDestinationSearchService destinationSearchService,
            IMapProviderResolver mapProviderResolver,
            IAMapAvailability aMapAvailability,
            IMapPrivacyConsentService mapPrivacyConsent,
            ICoordinateConversionService coordinateConversion)
        {
            _destinationSearchService = destinationSearchService;
            _mapProviderResolver = mapProviderResolver;
            _aMapAvailability = aMapAvailability;
            _mapPrivacyConsent = mapPrivacyConsent;
            _coordinateConversion = coordinateConversion;

            SearchCommand = new Command(async () => await PerformSearchAsync());
            ShowGoogleCommand = new Command(
                () => Render(MapProviderType.Google),
                () => CanSwitchTo(MapProviderType.Google));
            ShowNaverCommand = new Command(
                () => Render(MapProviderType.Naver),
                () => CanSwitchTo(MapProviderType.Naver));
            ShowAMapCommand = new Command(
                async () => await ShowAMapAsync(userInitiated: true),
                () => CanSwitchTo(MapProviderType.AMap));
        }

        private async Task PerformSearchAsync()
        {
            var query = Query?.Trim();
            if (string.IsNullOrEmpty(query))
            {
                ClearResults();
                Status = "Please enter a search query.";
                return;
            }

            _searchCts?.Cancel();
            var cts = new CancellationTokenSource();
            _searchCts = cts;

            IsBusy = true;
            Status = "Searching...";

            try
            {
                var places = await _destinationSearchService.SearchAsync(
                    new MapSearchRequest
                    {
                        Query = query,
                        MaxResults = 5
                    },
                    cts.Token);

                if (cts != _searchCts)
                    return;

                ClearResults();

                if (places.Count == 0)
                {
                    // Prefer the search service's explanation (for example "Google Places returned no results").
                    Status = _destinationSearchService is IDestinationSearchNotice { LastNotice: { } emptyNotice }
                        ? emptyNotice
                        : NoResultsStatus;
                    return;
                }

                foreach (var place in places)
                {
                    Results.Add(place);
                }

                SelectedResult = Results[0];

                // Partial-search notes from automatic provider selection (e.g. an AMap failure).
                if (_destinationSearchService is IDestinationSearchNotice { LastNotice: { } notice })
                {
                    Status = AppendNotice(Status, notice);
                }
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                // Superseded by a newer search; leave state to that search.
            }
            catch (DestinationSearchNotConfiguredException ex)
            {
                if (cts != _searchCts)
                    return;

                ClearResults();
                Status = ex.Message;
            }
            catch (DestinationSearchException ex)
            {
                if (cts != _searchCts)
                    return;

                System.Diagnostics.Debug.WriteLine($"LiveMapSearchViewModel: {ex.Message}");
                ClearResults();
                Status = $"Search failed. {ex.Message}";
            }
            catch (Exception ex)
            {
                if (cts != _searchCts)
                    return;

                // Unexpected failure: keep the page and fallback map usable.
                System.Diagnostics.Debug.WriteLine($"LiveMapSearchViewModel: unexpected {ex.GetType().Name}");
                ClearResults();
                Status = "Search failed.";
            }
            finally
            {
                if (cts == _searchCts)
                {
                    _searchCts = null;
                    IsBusy = false;
                }

                cts.Dispose();
            }
        }

        private void ClearResults()
        {
            Results.Clear();
            SelectedResult = null;
        }

        private void ApplySelection()
        {
            var place = _selectedResult;

            _destinationProvider = place == null ? null : ResolveMapProvider(place);

            if (place == null)
            {
                ShowFallback(null);
            }
            else if (_destinationProvider == MapProviderType.AMap)
            {
                ShowChinaDestination(place);
            }
            else if (_destinationProvider is { } provider && IsRenderable(provider))
            {
                // Render sets the status ("Found: ..." or the reason it cannot be shown).
                Render(provider);
            }
            else
            {
                // Keep the destination provider identity; show it pinned on the Google fallback.
                ShowFallback(PrepareGoogleFallback(place));
                Status = UnsupportedProviderStatus;
            }

            OnPropertyChanged(nameof(CountryText));
            OnPropertyChanged(nameof(SourceText));
            OnPropertyChanged(nameof(ProviderText));
            RefreshSwitchCommands();
        }

        /// <summary>
        /// Map provider for a result: the destination country's local map (AMap for mainland China,
        /// NAVER for South Korea) only when that provider's own search produced the result.
        /// Any other result, including a Google Places fallback in China or Korea, is shown on
        /// Google Maps with its original Google coordinates (no conversion).
        /// </summary>
        private MapProviderType ResolveMapProvider(MapPlace place)
        {
            var countryProvider = _mapProviderResolver.ResolveProviderType(place.CountryCode);
            return countryProvider is MapProviderType.AMap or MapProviderType.Naver &&
                   place.SearchSource != countryProvider
                ? MapProviderType.Google
                : countryProvider;
        }

        private string DescribeSelectedSource(MapPlace place)
        {
            var source = DescribeSearchSource(place.SearchSource);
            return _mapProviderResolver.ResolveProviderType(place.CountryCode) switch
            {
                MapProviderType.AMap when place.SearchSource != MapProviderType.AMap =>
                    $"{source} (fallback: AMap did not provide this result)",
                MapProviderType.Naver when place.SearchSource != MapProviderType.Naver =>
                    $"{source} (fallback: NAVER did not provide this result)",
                _ => source
            };
        }

        /// <summary>Joins a status and a notice as separate sentences, without doubled punctuation.</summary>
        private static string AppendNotice(string status, string notice)
        {
            var trimmed = status.TrimEnd();
            if (trimmed.Length == 0)
                return notice;

            var separator = trimmed[^1] is '.' or '!' or '?' ? " " : ". ";
            return trimmed + separator + notice;
        }

        private static string DescribeSearchSource(MapProviderType? source) => source switch
        {
            MapProviderType.Google => "Google Places",
            MapProviderType.AMap => "AMap POI search",
            MapProviderType.Naver => "NAVER search",
            _ => "not recorded"
        };

        /// <summary>
        /// Mainland China: AMap by default when available and consented; otherwise the existing
        /// Google fallback, with the reason shown. Asks for AMap consent once when it is undecided.
        /// </summary>
        private void ShowChinaDestination(MapPlace place)
        {
            if (_aMapAvailability.IsAvailable)
            {
                Render(MapProviderType.AMap);
                return;
            }

            ShowFallback(PrepareGoogleFallback(place));

            if (!_aMapAvailability.IsSupported)
            {
                Status = AMapUnsupportedStatus;
            }
            else if (_mapPrivacyConsent.HasAMapDecision)
            {
                Status = AMapNotEnabledStatus;
            }
            else
            {
                Status = AMapConsentPendingStatus;
                _ = ShowAMapAsync(userInitiated: false);
            }
        }

        /// <summary>
        /// Switches the selected China result to AMap, asking for consent first when needed.
        /// An explicit tap on the AMap button asks again after an earlier decline.
        /// </summary>
        private async Task ShowAMapAsync(bool userInitiated)
        {
            try
            {
                var place = _selectedResult;
                if (place == null || !_aMapAvailability.IsSupported)
                    return;

                if (!_aMapAvailability.IsAvailable)
                {
                    var accepted = await _mapPrivacyConsent.RequestAMapConsentAsync(askAgainIfDeclined: userInitiated);
                    if (!ReferenceEquals(place, _selectedResult))
                        return; // Selection changed while the prompt was open.

                    if (!accepted)
                    {
                        Status = AMapNotEnabledStatus;
                        RefreshSwitchCommands();
                        return;
                    }
                }

                Render(MapProviderType.AMap);
            }
            catch (Exception ex)
            {
                // Keep the current (Google) display usable.
                System.Diagnostics.Debug.WriteLine($"LiveMapSearchViewModel: AMap switch failed ({ex.GetType().Name}).");
                Status = AMapNotEnabledStatus;
            }
        }

        /// <summary>
        /// Renders the selected result with the given provider without repeating the search, and
        /// sets the status. The selected result keeps its original coordinates and datum; only the
        /// displayed copy is prepared for the provider. Returns false (with the reason shown) when
        /// it cannot be shown.
        /// </summary>
        private bool Render(MapProviderType provider)
        {
            var place = _selectedResult;
            if (place == null || !IsRenderable(provider))
                return false;

            if (!TryPrepareForProvider(place, provider, out var display, out var problem) || display == null)
            {
                if (provider == MapProviderType.AMap)
                {
                    ShowFallback(PrepareGoogleFallback(place));
                }

                Status = problem ?? $"Cannot show {place.Name} on {provider}.";
                RefreshSwitchCommands();
                return false;
            }

            _renderedProvider = provider;
            FallbackPlace = null;
            DisplayPlace = display;
            Status = problem == null ? $"Found: {place.Name}" : $"Found: {place.Name}. {problem}";

            OnPropertyChanged(nameof(RendererText));
            RefreshSwitchCommands();
            return true;
        }

        /// <summary>
        /// Display datum a map is documented to expect. Only datums established from provider
        /// documentation are listed; anything else is null and is never converted to.
        /// </summary>
        private static CoordinateSystem? GetEstablishedDisplayDatum(MapProviderType provider) => provider switch
        {
            // Google Maps Platform documents LatLng as WGS-84.
            MapProviderType.Google => CoordinateSystem.Wgs84,
            // NAVER Maps and the AMap Overseas Android SDK: display datum not yet verified.
            _ => null
        };

        /// <summary>
        /// Prepares a copy of <paramref name="place"/> for display on <paramref name="provider"/>.
        /// The selected result itself is never modified, so its original coordinates and datum are kept.
        /// Returns false (with <paramref name="problem"/>) when the place cannot be shown.
        /// When the target datum is not established, the source coordinate and datum are passed
        /// through unchanged and <paramref name="problem"/> explains any limitation.
        /// </summary>
        private bool TryPrepareForProvider(
            MapPlace place,
            MapProviderType provider,
            out MapPlace? display,
            out string? problem)
        {
            display = null;
            problem = null;

            if (place.Location == null)
            {
                problem = $"Cannot show {place.Name} on {provider}: the result has no coordinates.";
                return false;
            }

            // Keeps Location and CoordinateSystem.
            var copy = CopyForProvider(place, provider);
            var target = GetEstablishedDisplayDatum(provider);

            if (provider == MapProviderType.AMap && copy.CoordinateSystem == CoordinateSystem.Gcj02)
            {
                // AMap-native coordinates (AMap PoiSearch results) on AMap's own map: used directly,
                // without conversion. The AMap control positions the camera and draws the marker.
                display = copy;
                return true;
            }

            if (provider == MapProviderType.AMap && copy.CoordinateSystem == CoordinateSystem.Wgs84)
            {
                // Owner-approved (Stage 14B): a WGS-84 result (Google Places) switched to the AMap map is
                // converted to GCJ-02 with the existing conversion service and shown as an approximate,
                // converted pin. The conversion has not been independently validated. Only the display
                // copy is converted and renamed; the selected result is unchanged.
                var converted = _coordinateConversion.ConvertWgs84ToGcj02(copy);
                if (!converted.IsSuccess || converted.ConvertedPlace == null)
                {
                    problem = $"Cannot show {place.Name} on AMap: WGS-84 to GCJ-02 conversion {converted.Status}.";
                    return false;
                }

                display = converted.ConvertedPlace;
                display.Name = $"{place.Name} (approximate, converted)";
                problem = AMapConvertedPinNotice;
                return true;
            }

            if (target == null)
            {
                if (provider == MapProviderType.Naver)
                {
                    // Preserve the existing NAVER behaviour for WGS-84 (Google Places) results.
                    // Other datums are not converted until NAVER's coordinate requirement is verified.
                    if (copy.CoordinateSystem != CoordinateSystem.Wgs84)
                    {
                        problem = $"Cannot show {place.Name} on NAVER Maps: {copy.CoordinateSystem} coordinates are not supported yet.";
                        return false;
                    }

                    display = copy;
                    return true;
                }

                // AMap: no conversion; source coordinate and datum preserved. The AMap control
                // neither draws a marker nor positions the camera until the datum is verified.
                display = copy;
                problem = "Location marker temporarily unavailable on AMap pending coordinate verification.";
                return true;
            }

            if (copy.CoordinateSystem == target)
            {
                display = copy;
                return true;
            }

            // Source and target datums are both established and differ: convert.
            var result = target == CoordinateSystem.Gcj02
                ? _coordinateConversion.ConvertWgs84ToGcj02(copy)
                : _coordinateConversion.ConvertGcj02ToWgs84(copy);

            if (result.IsSuccess && result.ConvertedPlace != null)
            {
                display = result.ConvertedPlace;
                return true;
            }

            problem = $"Cannot show {place.Name} on {provider}: coordinate conversion {result.Status}.";
            return false;
        }

        /// <summary>
        /// Google fallback for a destination not rendered by its own provider. Keeps the destination
        /// provider identity (as before) and Google's WGS-84 datum; returns null (no pin) rather than
        /// a pin in the wrong datum.
        /// </summary>
        private MapPlace? PrepareGoogleFallback(MapPlace place)
        {
            if (!TryPrepareForProvider(place, MapProviderType.Google, out var display, out _) || display == null)
                return null;

            if (_destinationProvider is { } destination)
            {
                display.Provider = destination;
            }

            return display;
        }

        private void ShowFallback(MapPlace? place)
        {
            _renderedProvider = null;
            DisplayPlace = null;
            FallbackPlace = place;

            OnPropertyChanged(nameof(RendererText));
        }

        private bool CanSwitchTo(MapProviderType provider)
        {
            // South Korea: NAVER <-> Google. Mainland China: AMap <-> Google (AMap only where supported).
            if (_selectedResult == null || _renderedProvider == provider)
                return false;

            // A Google Places fallback in mainland China may also be viewed on the AMap map
            // (map display only, approximate converted pin; see TryPrepareForProvider).
            var isMainlandChinaResult =
                _mapProviderResolver.ResolveProviderType(_selectedResult.CountryCode) == MapProviderType.AMap;

            return _destinationProvider switch
            {
                MapProviderType.Naver => provider is MapProviderType.Naver or MapProviderType.Google,
                MapProviderType.AMap => provider == MapProviderType.Google ||
                                        (provider == MapProviderType.AMap && _aMapAvailability.IsSupported),
                MapProviderType.Google when isMainlandChinaResult =>
                    provider == MapProviderType.Google ||
                    (provider == MapProviderType.AMap && AMapCapabilities.MapRenderingEnabled && _aMapAvailability.IsSupported),
                _ => false
            };
        }

        private void RefreshSwitchCommands()
        {
            ShowGoogleCommand.ChangeCanExecute();
            ShowNaverCommand.ChangeCanExecute();
            ShowAMapCommand.ChangeCanExecute();
        }

        // Providers MapHostView can currently render (see Controls/MapHostView.cs).
        // AMap only when available on this device and consented (IAMapAvailability).
        private bool IsRenderable(MapProviderType provider)
        {
            return provider switch
            {
                MapProviderType.Google or MapProviderType.Naver => true,
                MapProviderType.AMap => _aMapAvailability.IsAvailable,
                _ => false
            };
        }

        private static MapPlace CopyForProvider(MapPlace place, MapProviderType provider)
        {
            return new MapPlace
            {
                Name = place.Name,
                LocalName = place.LocalName,
                Address = place.Address,
                LocalAddress = place.LocalAddress,
                City = place.City,
                CountryCode = place.CountryCode,
                Category = place.Category,
                Location = place.Location,
                CoordinateSystem = place.CoordinateSystem,
                Provider = provider,
                // The display provider changes; the search source never does.
                SearchSource = place.SearchSource,
                ProviderPlaceId = place.ProviderPlaceId,
                MapDeepLink = place.MapDeepLink
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
