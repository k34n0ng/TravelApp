using TravelApp.ViewModels;
using TravelApp.Views;
using Microsoft.Extensions.Logging;
using TravelApp.Controls;
using TravelApp.Services;
using Microsoft.Maui.LifecycleEvents;

namespace TravelApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .ConfigureMauiHandlers(handlers =>
                {
#if ANDROID
                    handlers.AddHandler<GoogleMapView, Platforms.Android.Handlers.GoogleMapViewHandler>();
                    handlers.AddHandler<NaverMapView, Platforms.Android.Handlers.NaverMapViewHandler>();
                    handlers.AddHandler<AMapMapView, Platforms.Android.Handlers.AMapMapViewHandler>();
#elif IOS
                    handlers.AddHandler<GoogleMapView, Platforms.iOS.Handlers.GoogleMapViewHandler>();
#endif
                })
                .ConfigureLifecycleEvents(events =>
                {
#if ANDROID
                    // AMap's TextureMapView requires activity pause/resume to be forwarded.
                    events.AddAndroid(android => android
                        .OnPause(_ => Platforms.Android.Handlers.AMapMapViewHandler.OnActivityPaused())
                        .OnResume(_ => Platforms.Android.Handlers.AMapMapViewHandler.OnActivityResumed()));
#endif
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Register map abstraction services
            builder.Services.AddSingleton<IMapProvider, GoogleMapProvider>();
            builder.Services.AddSingleton<IMapProvider, NaverMapProvider>();
            builder.Services.AddSingleton<IMapProviderRegistry, MapProviderRegistry>();
            builder.Services.AddSingleton<IMapProviderResolver, MapProviderResolver>();
            builder.Services.AddSingleton<IPlaceSearchService, PlaceSearchService>();
            builder.Services.AddSingleton<IPlaceDestinationResolver, PlaceDestinationResolver>();

            // Register live destination search (Google Places, existing Google API key)
            builder.Services.AddSingleton<IGoogleApiCredentialProvider, GoogleApiCredentialProvider>();
            builder.Services.AddSingleton<GooglePlacesDestinationSearchService>();
            builder.Services.AddSingleton<AMapDestinationSearchService>();
            // NAVER API HUB Local Search (South Korea). PROTOTYPE: credentials are present only in builds
            // that opt in with MerbyteNaverApiHubPrototype=true; otherwise it reports "not configured".
            builder.Services.AddSingleton<INaverApiHubCredentialProvider, NaverApiHubCredentialProvider>();
            builder.Services.AddSingleton<NaverPlaceSearchService>();
            // The only IDestinationSearchService: Google Places discovery first, then the destination
            // country's local search (mainland China → AMap, South Korea → NAVER, all else → none).
            builder.Services.AddSingleton<IDestinationSearchService, RoutedDestinationSearchService>();

            // Register AMap Web Services credential (prototype; to be replaced by a backend)
            builder.Services.AddSingleton<IAMapWebServiceCredentialProvider, AMapWebServiceCredentialProvider>();

            // Register coordinate conversion and AMap rendering support (Live Map Search)
            builder.Services.AddSingleton<IGcj02CoverageRegion, RectangleGcj02CoverageRegion>();
            builder.Services.AddSingleton<ICoordinateConversionService, CoordinateConversionService>();
            // Google Maps layer placement (Road/Hybrid: original; Satellite: GCJ-02 → WGS-84 for mainland China).
            builder.Services.AddSingleton<IGoogleMapPlacementService, GoogleMapPlacementService>();
            builder.Services.AddSingleton<IMapPrivacyConsentService, MapPrivacyConsentService>();
            builder.Services.AddSingleton<IAMapAvailability, AMapAvailability>();
            // TEMPORARY (AMap full-capability test branch): AMap search SDK feature tests.
            builder.Services.AddSingleton<IAMapFeatureTestService, AMapFeatureTestService>();

            // Register ViewModels
	    builder.Services.AddTransient<MapSearchDemoViewModel>();
            builder.Services.AddTransient<LiveMapSearchViewModel>();
            builder.Services.AddTransient<AMapFeatureTestViewModel>();

            // Register Pages
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<MapSearchDemoPage>();
            builder.Services.AddTransient<LiveMapSearchPage>();
            builder.Services.AddTransient<AMapFeatureTestPage>();

            return builder.Build();
        }
    }
}