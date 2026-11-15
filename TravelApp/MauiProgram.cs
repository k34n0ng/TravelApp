using TravelApp.ViewModels;
using TravelApp.Views;
using Microsoft.Extensions.Logging;
using TravelApp.Controls;
using TravelApp.Services;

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
#elif IOS
                    handlers.AddHandler<GoogleMapView, Platforms.iOS.Handlers.GoogleMapViewHandler>();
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
            builder.Services.AddSingleton<IDestinationSearchService, GooglePlacesDestinationSearchService>();

            // Register AMap Web Services credential (prototype; to be replaced by a backend)
            builder.Services.AddSingleton<IAMapWebServiceCredentialProvider, AMapWebServiceCredentialProvider>();

            // Register ViewModels
	    builder.Services.AddTransient<MapSearchDemoViewModel>();
            builder.Services.AddTransient<LiveMapSearchViewModel>();

            // Register Pages
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<MapSearchDemoPage>();
            builder.Services.AddTransient<LiveMapSearchPage>();

            return builder.Build();
        }
    }
}