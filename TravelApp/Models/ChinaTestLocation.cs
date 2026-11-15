namespace TravelApp.Models;

/// <summary>
/// A fixed China test location for the GCJ-02 Conversion page.
/// The GCJ-02 coordinate is <see cref="Place"/>.<see cref="MapPlace.Location"/>
/// (with <see cref="MapPlace.CoordinateSystem"/> = <see cref="CoordinateSystem.Gcj02"/>);
/// it is not duplicated here.
/// </summary>
public sealed class ChinaTestLocation
{
    public required string Id { get; init; }

    /// <summary>
    /// English name (<see cref="MapPlace.Name"/>), Chinese name (<see cref="MapPlace.LocalName"/>),
    /// city, address and GCJ-02 location. Treat as read-only.
    /// </summary>
    public required MapPlace Place { get; init; }

    /// <summary>
    /// Independent WGS-84 reference coordinate from <see cref="ReferenceSource"/>.
    /// Kept separately because it is independent survey data, not derived from <see cref="Place"/>.
    /// Null until verified.
    /// </summary>
    public GeoCoordinate? Wgs84Reference { get; init; }

    public string? ReferenceSource { get; init; }

    public VerificationStatus VerificationStatus { get; init; } = VerificationStatus.PendingVerification;
}
