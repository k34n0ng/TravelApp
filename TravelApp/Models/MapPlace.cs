namespace TravelApp.Models
{
    public class MapPlace
    {
        public string Name { get; set; } = string.Empty;
        public string? LocalName { get; set; }
        public string? Address { get; set; }
        public string? LocalAddress { get; set; }
        public string? City { get; set; }
        public string? CountryCode { get; set; }
        public string? Category { get; set; }
        public GeoCoordinate? Location { get; set; }
        public MapProviderType Provider { get; set; }

        /// <summary>
        /// The provider whose search actually produced this place (for example Google Places, AMap
        /// POI search or NAVER search). Independent of <see cref="Provider"/>, which can be changed
        /// to the map provider that displays the place. Null when the source is not recorded
        /// (fixtures and test data).
        /// </summary>
        public MapProviderType? SearchSource { get; set; }

        public string? ProviderPlaceId { get; set; }
        public string? MapDeepLink { get; set; }

        /// <summary>
        /// Coordinate system of <see cref="Location"/>. Defaults to WGS-84, the
        /// application's canonical representation; places from GCJ-02 sources
        /// (e.g. future AMap results) must set <see cref="CoordinateSystem.Gcj02"/> explicitly.
        /// Independent of <see cref="Provider"/>.
        /// </summary>
        public CoordinateSystem CoordinateSystem { get; set; } = CoordinateSystem.Wgs84;

        /// <summary>
        /// Returns a new <see cref="MapPlace"/> with every property copied from this
        /// instance except <see cref="Location"/> and <see cref="CoordinateSystem"/>,
        /// which are replaced. This instance is not modified.
        /// </summary>
        /// <remarks>
        /// This is a SHALLOW copy (<see cref="object.MemberwiseClone"/>). It is safe
        /// for the current properties because each is a string, an enum, or the
        /// immutable <see cref="GeoCoordinate"/>, so sharing references between the
        /// original and the copy cannot cause one to change the other.
        /// If a mutable reference-type property is added in future (for example a
        /// list, dictionary, or mutable object), this method must be updated to
        /// deep-copy that property, or the original and the copy will share it.
        /// </remarks>
        public MapPlace WithLocation(GeoCoordinate location, CoordinateSystem coordinateSystem)
        {
            ArgumentNullException.ThrowIfNull(location);

            var copy = (MapPlace)MemberwiseClone();
            copy.Location = location;
            copy.CoordinateSystem = coordinateSystem;
            return copy;
        }
    }
}