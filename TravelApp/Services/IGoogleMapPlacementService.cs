using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// Decides where a place is pinned on each Google Maps layer (Google-specific display logic).
/// Conversion itself is delegated to <see cref="ICoordinateConversionService"/>.
/// </summary>
public interface IGoogleMapPlacementService
{
    /// <summary>
    /// Creates the layer placement for <paramref name="place"/>. The place is not modified.
    /// </summary>
    GoogleMapPlacement Create(MapPlace place);
}
