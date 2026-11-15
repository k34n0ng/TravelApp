using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// The fixed set of China test locations for the GCJ-02 Conversion page. No user-added
/// locations and no search.
/// </summary>
public interface IChinaTestLocationDataset
{
    /// <summary>
    /// Returns the 15 approved test locations in their approved order. Each call returns new
    /// <see cref="ChinaTestLocation"/> and <see cref="MapPlace"/> instances, so a caller that
    /// modifies a returned place cannot affect other callers.
    /// </summary>
    IReadOnlyList<ChinaTestLocation> GetLocations();
}
