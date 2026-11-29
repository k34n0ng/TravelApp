using Microsoft.Maui.Controls;
using TravelApp.Models;

namespace TravelApp.Controls
{
    /// <summary>
    /// MAUI map view control for AMap (mainland China). Mirrors GoogleMapView / NaverMapView.
    /// </summary>
    /// <remarks>
    /// The coordinate datum expected by the AMap Overseas Android SDK is not yet verified. Until it
    /// is, the Android handler draws no <see cref="SelectedPlace"/> marker and does not position the
    /// camera from <see cref="InitialCenter"/>; the place keeps its source coordinates and datum.
    /// Only create this control when IAMapAvailability reports AMap as available: it has an
    /// Android handler only.
    /// </remarks>
    public class AMapMapView : View
    {
        public static readonly BindableProperty InitialCenterProperty =
            BindableProperty.Create(
                nameof(InitialCenter),
                typeof(GeoCoordinate),
                typeof(AMapMapView),
                default(GeoCoordinate));

        public static readonly BindableProperty InitialZoomProperty =
            BindableProperty.Create(
                nameof(InitialZoom),
                typeof(double),
                typeof(AMapMapView),
                10.0);

        public static readonly BindableProperty SelectedPlaceProperty =
            BindableProperty.Create(
                nameof(SelectedPlace),
                typeof(MapPlace),
                typeof(AMapMapView),
                default(MapPlace));

        /// <summary>Camera centre, in the same datum as <see cref="SelectedPlace"/>.</summary>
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
