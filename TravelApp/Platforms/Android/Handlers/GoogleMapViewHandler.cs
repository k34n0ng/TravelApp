using System;
using Android.Gms.Maps;
using Android.Gms.Maps.Model;
using Microsoft.Maui.Handlers;
using TravelApp.Controls;
using TravelApp.Models;

namespace TravelApp.Platforms.Android.Handlers
{
    public class GoogleMapViewHandler : ViewHandler<GoogleMapView, MapView>
    {
        private GoogleMap? _googleMap;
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
            var mapView = new MapView(Context);
            mapView.OnCreate(null);
            mapView.OnResume();
            mapView.GetMapAsync(new MapReadyCallback(OnMapReady));
            return mapView;
        }

        private void OnMapReady(GoogleMap googleMap)
        {
            _googleMap = googleMap;
            UpdateMapType();
            UpdateCamera();
            UpdateMarker();
        }

        private void UpdateCamera()
        {
            var target = VirtualView?.GetCameraTarget();
            if (_googleMap != null && target != null)
            {
                var latLng = new LatLng(target.Latitude, target.Longitude);

                var zoom = (float)VirtualView!.InitialZoom;

                _googleMap.MoveCamera(
                    CameraUpdateFactory.NewLatLngZoom(latLng, zoom));
            }
        }

        private void UpdateMapType()
        {
            if (_googleMap == null || VirtualView == null)
            {
                return;
            }

            _googleMap.MapType = VirtualView.MapLayer switch
            {
                GoogleMapLayer.Satellite => GoogleMap.MapTypeSatellite,
                GoogleMapLayer.Hybrid => GoogleMap.MapTypeHybrid,
                _ => GoogleMap.MapTypeNormal
            };
        }

        /// <summary>
        /// Layer switch: move the camera only if the pin itself moved (mainland China, Road/Hybrid ↔
        /// Satellite), keeping the user's zoom. Otherwise the camera is left exactly where it is.
        /// </summary>
        private void RecenterIfMarkerMoved(GeoCoordinate? previous)
        {
            if (_googleMap == null || !GoogleMapPlacement.MarkerMoved(previous, _markerLocation))
            {
                return;
            }

            _googleMap.MoveCamera(
                CameraUpdateFactory.NewLatLng(new LatLng(_markerLocation!.Latitude, _markerLocation.Longitude)));
        }

        private void UpdateMarker()
        {
            if (_googleMap == null)
            {
                return;
            }

            if (_currentMarker != null)
            {
                _currentMarker.Remove();
                _currentMarker = null;
            }

            _markerLocation = null;

            var place = VirtualView?.GetMarkerPlace();
            if (place?.Location != null)
            {
                var latLng = new LatLng(
                    place.Location.Latitude,
                    place.Location.Longitude);

                var markerOptions = new MarkerOptions()
                    .SetPosition(latLng)
                    .SetTitle(place.Name ?? string.Empty);

                _currentMarker = _googleMap.AddMarker(markerOptions);
                _markerLocation = place.Location;
            }
        }

        private static void MapInitialCenter(GoogleMapViewHandler handler, GoogleMapView view)
        {
            handler.UpdateCamera();
        }

        private static void MapInitialZoom(GoogleMapViewHandler handler, GoogleMapView view)
        {
            handler.UpdateCamera();
        }

        private static void MapSelectedPlace(GoogleMapViewHandler handler, GoogleMapView view)
        {
            handler.UpdateMarker();
        }

        private static void MapPlacement(GoogleMapViewHandler handler, GoogleMapView view)
        {
            handler.UpdateCamera();
            handler.UpdateMarker();
        }

        private static void MapMapLayer(GoogleMapViewHandler handler, GoogleMapView view)
        {
            var previous = handler._markerLocation;
            handler.UpdateMapType();
            handler.UpdateMarker();
            handler.RecenterIfMarkerMoved(previous);
        }

        protected override void DisconnectHandler(MapView platformView)
        {
            if (_currentMarker != null)
            {
                _currentMarker.Remove();
                _currentMarker = null;
            }
            _markerLocation = null;
            _googleMap = null;
            platformView.OnDestroy();
            base.DisconnectHandler(platformView);
        }

        private class MapReadyCallback : Java.Lang.Object, IOnMapReadyCallback
        {
            private readonly Action<GoogleMap> _onMapReady;

            public MapReadyCallback(Action<GoogleMap> onMapReady)
            {
                _onMapReady = onMapReady;
            }

            public void OnMapReady(GoogleMap googleMap)
            {
                _onMapReady?.Invoke(googleMap);
            }
        }
    }
}