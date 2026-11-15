using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// The 15 approved China test locations.
/// </summary>
/// <remarks>
/// <para>
/// PLACEHOLDER DATA. Only the English name, Chinese name and city are populated. Address,
/// GCJ-02 location, independent WGS-84 reference and reference source are null, and every
/// record is <see cref="VerificationStatus.PendingVerification"/>. No coordinate or address
/// has been invented or recalled from memory.
/// </para>
/// <para>
/// Every place uses <see cref="CoordinateSystem.Gcj02"/> (the system its location will be
/// expressed in) and <see cref="MapProviderType.AMap"/>. The provider value records the
/// INTENDED provider association for mainland-China places; it is not a verified coordinate
/// source. The source of record is <see cref="ChinaTestLocation.ReferenceSource"/>.
/// </para>
/// <para>
/// To add verified data later, set Place.Address and Place.Location (GCJ-02), and set
/// Wgs84Reference, ReferenceSource and VerificationStatus.Verified together.
/// </para>
/// </remarks>
public sealed class ChinaTestLocationDataset : IChinaTestLocationDataset
{
    private static readonly (string Id, string EnglishName, string ChineseName, string City)[]
        Entries =
    [
        ("palace-museum", "Palace Museum (Forbidden City)", "故宫博物院", "Beijing"),
        ("mutianyu-great-wall", "Mutianyu Great Wall", "慕田峪长城", "Beijing"),
        ("temple-of-heaven", "Temple of Heaven", "天坛", "Beijing"),
        ("bund-viewing-platform", "The Bund Viewing Platform", "外滩观景台", "Shanghai"),
        ("oriental-pearl-tower", "Oriental Pearl Tower", "东方明珠广播电视塔", "Shanghai"),
        ("yu-garden", "Yu Garden", "豫园", "Shanghai"),
        ("terracotta-army-museum", "Terracotta Army Museum", "秦始皇兵马俑博物馆", "Xi'an"),
        ("xian-ancient-city-wall", "Xi'an Ancient City Wall", "西安城墙", "Xi'an"),
        (
            "chengdu-panda-base",
            "Chengdu Research Base of Giant Panda Breeding",
            "成都大熊猫繁育研究基地",
            "Chengdu"
        ),
        ("west-lake", "West Lake Scenic Area", "杭州西湖风景名胜区", "Hangzhou"),
        (
            "zhangjiajie-forest-park",
            "Zhangjiajie National Forest Park",
            "张家界国家森林公园",
            "Zhangjiajie"
        ),
        ("li-river", "Li River Scenic Area", "漓江景区", "Guilin"),
        (
            "hongyadong-viewing-platform",
            "Hongyadong Viewing Platform",
            "洪崖洞夜景观景台",
            "Chongqing"
        ),
        ("canton-tower", "Canton Tower", "广州塔", "Guangzhou"),
        ("ping-an-finance-centre", "Ping An Finance Centre", "平安金融中心", "Shenzhen"),
    ];

    /// <inheritdoc />
    public IReadOnlyList<ChinaTestLocation> GetLocations()
    {
        var locations = new ChinaTestLocation[Entries.Length];
        for (var i = 0; i < Entries.Length; i++)
        {
            locations[i] = Create(Entries[i]);
        }

        return Array.AsReadOnly(locations);
    }

    private static ChinaTestLocation Create(
        (string Id, string EnglishName, string ChineseName, string City) entry) =>
        new()
        {
            Id = entry.Id,
            Place = new MapPlace
            {
                Name = entry.EnglishName,
                LocalName = entry.ChineseName,
                City = entry.City,
                CountryCode = "CN",
                Address = null,              // pending verification
                Location = null,             // GCJ-02; pending verification
                CoordinateSystem = CoordinateSystem.Gcj02,
                Provider = MapProviderType.AMap,
            },
            Wgs84Reference = null,           // pending verification
            ReferenceSource = null,          // pending verification
            VerificationStatus = VerificationStatus.PendingVerification,
        };
}
