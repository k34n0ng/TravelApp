using Microsoft.Maui.Controls;
using TravelApp.Models;

namespace TravelApp.Controls
{
    public class GoogleMapView : View
    {
        public static readonly BindableProperty InitialCenterProperty =
            BindableProperty.Create(
                nameof(InitialCenter),
                typeof(GeoCoordinate),
                typeof(GoogleMapView),
                default(GeoCoordinate));

        public static readonly BindableProperty InitialZoomProperty =
            BindableProperty.Create(
                nameof(InitialZoom),
                typeof(double),
                typeof(GoogleMapView),
                10.0);

        public static readonly BindableProperty SelectedPlaceProperty =
            BindableProperty.Create(
                nameof(SelectedPlace),
                typeof(MapPlace),
                typeof(GoogleMapView),
                default(MapPlace));

        /// <summary>
        /// Google Maps base layer. Road by default.
        /// </summary>
        public static readonly BindableProperty MapLayerProperty =
            BindableProperty.Create(
                nameof(MapLayer),
                typeof(GoogleMapLayer),
                typeof(GoogleMapView),
                GoogleMapLayer.Road);

        /// <summary>
        /// Layer-specific pin positions. When set, the marker (and camera target) come from
        /// <see cref="GoogleMapPlacement.GetMarkerPlace"/> for the current <see cref="MapLayer"/>
        /// instead of <see cref="SelectedPlace"/> and <see cref="InitialCenter"/>.
        /// </summary>
        public static readonly BindableProperty PlacementProperty =
            BindableProperty.Create(
                nameof(Placement),
                typeof(GoogleMapPlacement),
                typeof(GoogleMapView),
                default(GoogleMapPlacement));

        public GoogleMapLayer MapLayer
        {
            get => (GoogleMapLayer)GetValue(MapLayerProperty);
            set => SetValue(MapLayerProperty, value);
        }

        public GoogleMapPlacement? Placement
        {
            get => (GoogleMapPlacement?)GetValue(PlacementProperty);
            set => SetValue(PlacementProperty, value);
        }

        /// <summary>The place to pin for the current layer (from <see cref="Placement"/> when set).</summary>
        public MapPlace? GetMarkerPlace() =>
            Placement != null ? Placement.GetMarkerPlace(MapLayer) : SelectedPlace;

        /// <summary>The camera target: the current layer's pin, or <see cref="InitialCenter"/> without a placement.</summary>
        public GeoCoordinate? GetCameraTarget() =>
            Placement != null
                ? Placement.GetMarkerPlace(MapLayer)?.Location ?? Placement.Place.Location
                : InitialCenter;

        public GeoCoordinate? InitialCenter
        {
            get => (GeoCoordinate?)GetValue(InitialCenterProperty);
            set => SetValue(InitialCenterProperty, value);
        }

        public double InitialZoom
        {
            get => (double)GetValue(InitialZoomProperty);
            set => SetValue(InitialZoomProperty, value);
        }

        public MapPlace? SelectedPlace
        {
            get => (MapPlace?)GetValue(SelectedPlaceProperty);
            set => SetValue(SelectedPlaceProperty, value);
        }
    }
}