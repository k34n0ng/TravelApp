using CoreLocation;
using Google.Maps;
using Microsoft.Maui.Handlers;
using TravelApp.Controls;
using TravelApp.Models;

namespace TravelApp.Platforms.iOS.Handlers
{
    public class GoogleMapViewHandler : ViewHandler<GoogleMapView, MapView>
    {
        private Marker? _currentMarker;
        // Coordinate of the marker currently drawn (null when none), to detect pin moves on layer switch.
        private GeoCoordinate? _markerLocation;

        public static IPropertyMapper<GoogleMapView, GoogleMapViewHandler> Mapper =
            new PropertyMapper<GoogleMapView, GoogleMapViewHandler>(ViewMapper)
            {
                [nameof(GoogleMapView.InitialCenter)] = MapInitialCenter,
                [nameof(GoogleMapView.InitialZoom)] = MapInitialZoom,
                [nameof(GoogleMapView.SelectedPlace)] = MapSelectedPlace,
                [nameof(GoogleMapView.Placement)] = MapPlacement,
                [nameof(GoogleMapView.MapLayer)] = MapMapLayer
            };

        public GoogleMapViewHandler() : base(Mapper)
        {
        }

        public GoogleMapViewHandler(IPropertyMapper mapper) : base(mapper ?? Mapper)
        {
        }

        protected override MapView CreatePlatformView()
        {
            var mapView = new MapView();
            UpdateMapType(mapView);
            UpdateCamera(mapView);
            UpdateMarker(mapView);
            return mapView;
        }

        private void UpdateCamera(MapView mapView)
        {
            var target = VirtualView?.GetCameraTarget();
            if (target != null)
            {
                var coord = new CLLocationCoordinate2D(target.Latitude, target.Longitude);
                var camera = CameraPosition.FromCamera(coord, (float)VirtualView!.InitialZoom);
                mapView.Camera = camera;
            }
        }

        private void UpdateMapType(MapView mapView)
        {
            if (VirtualView == null)
            {
                return;
            }

            mapView.MapType = VirtualView.MapLayer switch
            {
                GoogleMapLayer.Satellite => MapViewType.Satellite,
                GoogleMapLayer.Hybrid => MapViewType.Hybrid,
                _ => MapViewType.Normal
            };
        }

        /// <summary>
        /// Layer switch: move the camera only if the pin itself moved (mainland China, Road/Hybrid ↔
        /// Satellite), keeping the user's zoom. Otherwise the camera is left exactly where it is.
        /// </summary>
        private void RecenterIfMarkerMoved(MapView mapView, GeoCoordinate? previous)
        {
            if (!GoogleMapPlacement.MarkerMoved(previous, _markerLocation))
            {
                return;
            }

            var coord = new CLLocationCoordinate2D(_markerLocation!.Latitude, _markerLocation.Longitude);
            mapView.Camera = CameraPosition.FromCamera(coord, mapView.Camera.Zoom);
        }

        private void UpdateMarker(MapView mapView)
        {
            if (_currentMarker != null)
            {
                _currentMarker.Map = null;
                _currentMarker = null;
            }

            _markerLocation = null;

            var place = VirtualView?.GetMarkerPlace();
            if (place?.Location != null)
            {
                var coord = new CLLocationCoordinate2D(place.Location.Latitude, place.Location.Longitude);
                var marker = Marker.FromPosition(coord);
                marker.Title = place.Name ?? string.Empty;
                marker.Map = mapView;
                _currentMarker = marker;
                _markerLocation = place.Location;
            }
        }

        private static void MapInitialCenter(GoogleMapViewHandler handler, GoogleMapView view)
        {
            if (handler.PlatformView != null)
            {
                handler.UpdateCamera(handler.PlatformView);
            }
        }

        private static void MapInitialZoom(GoogleMapViewHandler handler, GoogleMapView view)
        {
            if (handler.PlatformView != null)
            {
                handler.UpdateCamera(handler.PlatformView);
            }
        }

        private static void MapSelectedPlace(GoogleMapViewHandler handler, GoogleMapView view)
        {
            if (handler.PlatformView != null)
            {
                handler.UpdateMarker(handler.PlatformView);
            }
        }

        private static void MapPlacement(GoogleMapViewHandler handler, GoogleMapView view)
        {
            if (handler.PlatformView != null)
            {
                handler.UpdateCamera(handler.PlatformView);
                handler.UpdateMarker(handler.PlatformView);
            }
        }

        private static void MapMapLayer(GoogleMapViewHandler handler, GoogleMapView view)
        {
            if (handler.PlatformView != null)
            {
                var previous = handler._markerLocation;
                handler.UpdateMapType(handler.PlatformView);
                handler.UpdateMarker(handler.PlatformView);
                handler.RecenterIfMarkerMoved(handler.PlatformView, previous);
            }
        }

        protected override void DisconnectHandler(MapView platformView)
        {
            if (_currentMarker != null)
            {
                _currentMarker.Map = null;
                _currentMarker = null;
            }
            _markerLocation = null;
            base.DisconnectHandler(platformView);
        }
    }
}