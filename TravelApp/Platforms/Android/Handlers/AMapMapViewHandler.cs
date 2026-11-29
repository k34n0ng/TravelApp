using System.Diagnostics;
using Com.Amap.Api.Maps;
using Com.Amap.Api.Maps.Model;
using Microsoft.Maui.Handlers;
using TravelApp.Controls;
using TravelApp.Models;
using AMapController = Com.Amap.Api.Maps.AMap;

namespace TravelApp.Platforms.Android.Handlers
{
    /// <summary>
    /// MAUI handler that renders <see cref="AMapMapView"/> with the AMap Overseas Android SDK
    /// (TravelApp.AMap.Android binding). Uses TextureMapView, which composes correctly with the
    /// other map views sharing the Live Map Search layout.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Created only when IAMapAvailability reports AMap as available (Android, ARM64 native
    /// libraries present, key configured, privacy consent granted). The AMap SDK requires the
    /// privacy-compliance calls before any map object is constructed; consent has therefore
    /// already been obtained when <see cref="CreatePlatformView"/> runs.
    /// </para>
    /// <para>
    /// The API key is read by the SDK itself from the com.amap.api.v2.apikey manifest meta-data.
    /// Lifecycle: OnCreate/OnResume on creation, OnPause/OnDestroy on disconnect, and activity
    /// pause/resume forwarded through <see cref="OnActivityPaused"/> / <see cref="OnActivityResumed"/>.
    /// </para>
    /// </remarks>
    public class AMapMapViewHandler : ViewHandler<AMapMapView, TextureMapView>
    {
        private static readonly List<AMapMapViewHandler> ActiveHandlers = new();

        private AMapController? _map;
        private Marker? _currentMarker;
        private bool _resumed;

        public static IPropertyMapper<AMapMapView, AMapMapViewHandler> Mapper =
            new PropertyMapper<AMapMapView, AMapMapViewHandler>(ViewMapper)
            {
                [nameof(AMapMapView.InitialCenter)] = MapInitialCenter,
                [nameof(AMapMapView.InitialZoom)] = MapInitialZoom,
                [nameof(AMapMapView.SelectedPlace)] = MapSelectedPlace,
            };

        public AMapMapViewHandler() : base(Mapper)
        {
        }

        public AMapMapViewHandler(IPropertyMapper mapper) : base(mapper ?? Mapper)
        {
        }

        protected override TextureMapView CreatePlatformView()
        {
            // Required by the AMap SDK before constructing any map object (SDK 8.1.0+).
            // Consent was granted by the user (IMapPrivacyConsentService) before this control was created.
            MapsInitializer.UpdatePrivacyShow(Context, true, true);
            MapsInitializer.UpdatePrivacyAgree(Context, true);

            var mapView = new TextureMapView(Context);
            mapView.OnCreate(null);
            mapView.OnResume();
            _resumed = true;
            _map = mapView.Map;
            return mapView;
        }

        protected override void ConnectHandler(TextureMapView platformView)
        {
            base.ConnectHandler(platformView);
            lock (ActiveHandlers)
            {
                ActiveHandlers.Add(this);
            }
        }

        protected override void DisconnectHandler(TextureMapView platformView)
        {
            lock (ActiveHandlers)
            {
                ActiveHandlers.Remove(this);
            }

            RemoveMarker();
            _map = null;

            if (_resumed)
            {
                platformView.OnPause();
                _resumed = false;
            }

            platformView.OnDestroy();
            base.DisconnectHandler(platformView);
        }

        /// <summary>Forwards the activity's OnPause to live AMap views (registered in MauiProgram).</summary>
        public static void OnActivityPaused()
        {
            foreach (var handler in Snapshot())
            {
                if (handler._resumed && handler.PlatformView != null)
                {
                    handler.PlatformView.OnPause();
                    handler._resumed = false;
                }
            }
        }

        /// <summary>Forwards the activity's OnResume to live AMap views (registered in MauiProgram).</summary>
        public static void OnActivityResumed()
        {
            foreach (var handler in Snapshot())
            {
                if (!handler._resumed && handler.PlatformView != null)
                {
                    handler.PlatformView.OnResume();
                    handler._resumed = true;
                }
            }
        }

        private static AMapMapViewHandler[] Snapshot()
        {
            lock (ActiveHandlers)
            {
                return ActiveHandlers.ToArray();
            }
        }

        private void UpdateCamera()
        {
            // The camera follows the selected place itself, so camera centre and marker are the same point.
            var place = VirtualView?.SelectedPlace;
            if (_map == null || place?.Location == null || !IsAMapNative(place))
            {
                // No AMap-native coordinates: the map keeps its own default position.
                return;
            }

            _map.MoveCamera(CameraUpdateFactory.NewLatLngZoom(
                new LatLng(place.Location.Latitude, place.Location.Longitude),
                (float)VirtualView!.InitialZoom));
        }

        private void UpdateMarker()
        {
            if (_map == null)
            {
                return;
            }

            RemoveMarker();

            var place = VirtualView?.SelectedPlace;
            if (place?.Location == null)
            {
                return;
            }

            if (!IsAMapNative(place))
            {
                // Never draw coordinates whose datum AMap may interpret differently.
                Debug.WriteLine("AMapMapViewHandler: marker not drawn; coordinates are not AMap-native.");
                return;
            }

            var options = new MarkerOptions()
                .InvokePosition(new LatLng(place.Location.Latitude, place.Location.Longitude))!
                .InvokeTitle(place.LocalName ?? place.Name ?? string.Empty);

            _currentMarker = _map.AddMarker(options);
        }

        private void RemoveMarker()
        {
            if (_currentMarker != null)
            {
                _currentMarker.Remove();
                _currentMarker = null;
            }
        }

        // Only AMap POI results with AMap-native GCJ-02 coordinates are passed directly to the AMap
        // camera and marker, without conversion. Coordinates from other sources (e.g. Google Places
        // WGS-84) are excluded until their compatibility with the AMap map SDK is verified.
        private static bool IsAMapNative(MapPlace place) =>
            place.Provider == MapProviderType.AMap &&
            place.CoordinateSystem == CoordinateSystem.Gcj02;

        private static void MapInitialCenter(AMapMapViewHandler handler, AMapMapView view) => handler.UpdateCamera();

        private static void MapInitialZoom(AMapMapViewHandler handler, AMapMapView view) => handler.UpdateCamera();

        private static void MapSelectedPlace(AMapMapViewHandler handler, AMapMapView view)
        {
            handler.UpdateMarker();
            handler.UpdateCamera();
        }
    }
}
