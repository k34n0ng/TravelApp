using Microsoft.Maui.Controls;
using TravelApp.Models;
using TravelApp.Services;

namespace TravelApp.Controls;

public class MapHostView : ContentView
{
    private readonly IMapProviderResolver _resolver;

    public static readonly BindableProperty PlaceProperty =
        BindableProperty.Create(
            nameof(Place),
            typeof(MapPlace),
            typeof(MapHostView),
            null,
            BindingMode.OneWay,
            propertyChanged: OnPlaceChanged);

    public MapPlace? Place
    {
        get => (MapPlace?)GetValue(PlaceProperty);
        set => SetValue(PlaceProperty, value);
    }

    /// <summary>Layer placement passed to a Google map; ignored by other providers.</summary>
    public static readonly BindableProperty GooglePlacementProperty =
        BindableProperty.Create(
            nameof(GooglePlacement),
            typeof(GoogleMapPlacement),
            typeof(MapHostView),
            null,
            BindingMode.OneWay,
            propertyChanged: OnGoogleSettingsChanged);

    /// <summary>Base layer passed to a Google map; ignored by other providers.</summary>
    public static readonly BindableProperty GoogleMapLayerProperty =
        BindableProperty.Create(
            nameof(GoogleMapLayer),
            typeof(GoogleMapLayer),
            typeof(MapHostView),
            GoogleMapLayer.Road,
            BindingMode.OneWay,
            propertyChanged: OnGoogleSettingsChanged);

    public GoogleMapPlacement? GooglePlacement
    {
        get => (GoogleMapPlacement?)GetValue(GooglePlacementProperty);
        set => SetValue(GooglePlacementProperty, value);
    }

    public GoogleMapLayer GoogleMapLayer
    {
        get => (GoogleMapLayer)GetValue(GoogleMapLayerProperty);
        set => SetValue(GoogleMapLayerProperty, value);
    }

    // Layer or placement changes update the existing Google map in place (no new control, no search).
    private static void OnGoogleSettingsChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var host = (MapHostView)bindable;
        if (host.Content is GoogleMapView googleMap)
        {
            host.ApplyGoogleSettings(googleMap);
        }
    }

    private void ApplyGoogleSettings(GoogleMapView googleMap)
    {
        // Only a placement prepared for this place is used.
        googleMap.Placement = GooglePlacement != null && ReferenceEquals(GooglePlacement.Place, Place)
            ? GooglePlacement
            : null;
        googleMap.MapLayer = GoogleMapLayer;
    }

    public MapHostView()
    {
        _resolver = Application.Current?.Handler?.MauiContext?.Services
            .GetService<IMapProviderResolver>()
            ?? throw new InvalidOperationException(
                "IMapProviderResolver not registered.");
    }

    private static void OnPlaceChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var host = (MapHostView)bindable;
        host.UpdateMapControl((MapPlace?)newValue);
    }

    private void UpdateMapControl(MapPlace? place)
    {
        if (place == null)
        {
            Content = null;
            return;
        }

        try
        {
            View mapControl = place.Provider switch
            {
                MapProviderType.Google => new GoogleMapView(),
                MapProviderType.Naver => new NaverMapView(),
                // Only requested when IAMapAvailability reports AMap as available (see LiveMapSearchViewModel).
                MapProviderType.AMap => new AMapMapView(),
                _ => throw new NotSupportedException(
                    $"Provider not supported by MapHostView: {place.Provider}")
            };

            if (mapControl is GoogleMapView googleMap)
            {
                googleMap.InitialCenter = place.Location;
                googleMap.SelectedPlace = place;
                ApplyGoogleSettings(googleMap);
            }
            else if (mapControl is NaverMapView naverMap)
            {
                naverMap.InitialCenter = place.Location;
                naverMap.SelectedPlace = place;
            }
            else if (mapControl is AMapMapView aMap)
            {
                aMap.InitialCenter = place.Location;
                aMap.SelectedPlace = place;
            }

            Content = mapControl;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"MapHostView failed to create map for provider '{place.Provider}': {ex}");

            Content = null;
        }
    }
}