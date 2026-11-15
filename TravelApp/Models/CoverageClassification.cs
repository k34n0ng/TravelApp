namespace TravelApp.Models;

/// <summary>
/// Classification of a WGS-84 position against the mainland-China GCJ-02 coverage region.
/// </summary>
public enum CoverageClassification
{
    /// <summary>Inside the region and at least the safety margin away from every boundary.</summary>
    Covered = 0,

    /// <summary>Inside the region but within the safety margin of a boundary.</summary>
    NearBoundary,

    /// <summary>Not inside the region.</summary>
    Outside
}
