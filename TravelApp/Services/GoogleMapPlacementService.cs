using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Google Maps layer placement (Task A).
/// <list type="bullet">
/// <item>GCJ-02 place (mainland China): Road and Hybrid use the original coordinate; Satellite uses
/// the GCJ-02 → WGS-84 conversion from <see cref="ICoordinateConversionService"/>, computed once and
/// only when Satellite is first shown.</item>
/// <item>Any other place (WGS-84, including South Korea NAVER results, Hong Kong, Macau and all
/// non-China places): its own coordinate on every layer; never converted.</item>
/// </list>
/// </summary>
public sealed class GoogleMapPlacementService : IGoogleMapPlacementService
{
    private readonly ICoordinateConversionService _coordinateConversion;

    public GoogleMapPlacementService(ICoordinateConversionService coordinateConversion)
    {
        _coordinateConversion = coordinateConversion;
    }

    public GoogleMapPlacement Create(MapPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);

        if (place.CoordinateSystem != CoordinateSystem.Gcj02 || place.Location == null)
        {
            return new GoogleMapPlacement(place, () => (place, null));
        }

        return new GoogleMapPlacement(place, () => ConvertForSatellite(place));
    }

    private (MapPlace? Place, string? Notice) ConvertForSatellite(MapPlace place)
    {
        var result = _coordinateConversion.ConvertGcj02ToWgs84(place);
        if (result.IsSuccess && result.ConvertedPlace != null)
        {
            return (result.ConvertedPlace,
                "Satellite: pin converted from GCJ-02 to WGS-84 to match the imagery (approximate; conversion not independently verified).");
        }

        // No pin rather than a pin about 350 m off the imagery.
        return (null, $"Satellite: no pin shown; GCJ-02 to WGS-84 conversion {result.Status}.");
    }
}
