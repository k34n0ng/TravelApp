# GCJ-02 Validation — Independent WGS-84 Reference Source Assessment

Stage 4A.2, 2026-11-30. Documentation only; research findings, no data
downloaded or processed. Companion to
`docs/gcj02-eight-location-validation-register.md`.

## 1. Purpose and criteria

Measurement A needs an independent WGS-84 reference for the exact physical
reference point of each of the eight locations. A candidate source is
suitable only if it meets all of these:

1.  **Zero cost** for the whole lifecycle (owner constraint): no paid
    data, licence, subscription, paid tier or usage charge; free trials or
    credits that later become chargeable do not qualify.
2.  **Licence** permits the intended use, including commercial use, and
    any required attribution can be met.
3.  **Documented datum**: WGS-84 (or a frame documented as equivalent at
    the required accuracy).
4.  **Documented positional accuracy**, good enough for the acceptance
    rules (under 30 m preferred, under 100 m mandatory, per location).
5.  **Independence** from AMap, GCJ-02 and our own conversion algorithm.
6.  **Point identity**: the exact physical reference point (entrance,
    building corner, POI) can be identified reproducibly.

Three validation concepts are kept separate:

| Concept | Compares | Evidence so far |
|---|---|---|
| A. Algorithm agreement | LDDGO vs TripTrace | Done; supplementary only (register section 8) |
| B. Geographic accuracy (Measurement A) | Independent WGS-84 reference vs TripTrace output | None; this assessment selects candidate sources |
| C. Map display alignment (Measurement B) | Google road and satellite layers vs AMap | None |

## 2. Copernicus Sentinel-2 Global Reference Image (GRI)

Sources read:

-   ESA, "Copernicus Sentinel-2 Global Reference Image (GRI) now on
    CDSE" (18 February 2026):
    https://sentinels.copernicus.eu/-/copernicus-sentinel-2-global-reference-image-gri-now-on-cdse
-   ESA, "Access to the Copernicus Sentinel-2 Global Reference Image
    (GRI)" (12 July 2023):
    https://sentinels.copernicus.eu/-/access-to-the-copernicus-sentinel-2-global-reference-image-gri-
-   Copernicus Sentinel data licence (rev. 1):
    https://ewds.climate.copernicus.eu/licences/ec-sentinel
-   Sentinel-2 L1C Data Quality Report, August 2025:
    https://sentiwiki.copernicus.eu/__attachments/1673423/OMPC.CS.DQR.001.07-2025-Sentinel-2-MSI-L1C-DQR-August-2025-114.pdf
    — **returned HTTP 404**; nothing from it is verified here. (Stage 2.4
    used the November 2026 L1C Data Quality Report for refined-product
    geolocation figures.)

Findings:

| Claim | Status | Evidence |
|---|---|---|
| Coverage includes China | **Inferred, not stated** | 2026 page: "covering nearly all land masses except Antarctica"; 2023 page: "land and coastal areas worldwide (except high latitude areas)". China is not named; no China-specific gaps or cloud statistics were found. |
| Global geolocation uncertainty better than 6 m | Verified as stated | "global geolocation uncertainty better than 6 m" (2026 page). **No confidence level** (sigma, CE90) is given. |
| Reference imagery acquired 2015–2018 | Verified | "acquired between 2015 to 2018" (2026 page). |
| 10 m reference band B04 | Verified | "reference band (B04)" (2026); "central band B04, 10m resolution" (2023, original L1B products). |
| Includes Level-1C imagery and GCP databases | Verified (existence) | L1C tiles and Ground Control Points on CDSE (2026); four versions: multi-layer GRI in L1B and L1C, GCP database in L1B and L1C (2023). |
| Cloud | Partial | "mostly (but not entirely) cloud-free". |
| Licence: free, full and open; reproduction, distribution, adaptation, modification and combination | Verified | Licence rev. 1, "in so far as it is lawful". |
| Commercial use | **Not stated explicitly** | The licence does not use the word "commercial"; commercial use falls under the general permitted uses above. Needs confirmation before relying on it commercially. |
| Attribution | Verified | "Copernicus Sentinel data [Year]"; for modified data "Contains modified Copernicus Sentinel data [Year]". |
| Limits and warranty | Verified | Possible EU limitations for security, third-party rights or service disruption; no warranty of quality or suitability; users renounce damage claims. |
| Registration, cost and quotas for download | **Not verified** | Access via CDSE STAC collections `sentinel-2-gri-l1c` and `sentinel-2-gri-l1c-gcp`, and an S3 bucket requiring credentials; the credential/registration documentation was not read. |

Unverified details: the GCP database's format, coordinate values, datum
(WGS-84 vs ITRF), density, per-point accuracy, and whether GCPs are image
chips or surveyed points. Whether GCP records could serve as independent
control points near the eight locations, or whether the imagery is only
suitable for visual reference, is **not yet established**.

Cautions:

-   The "better than 6 m" figure is imagery geolocation uncertainty. It is
    not the accuracy of manually identifying a specific entrance, building
    corner or POI on 10 m pixels, which adds picking error (Stage 2.4
    estimated a total of roughly 20–30 m at 95%, unmeasured).
-   GRI alone does not prove the physical reference point of any of the
    eight locations; the point must still be identified and defined.

Zero-cost assessment: **potentially suitable**, subject to confirming
(a) free CDSE access with no chargeable quotas for this use,
(b) commercial-use applicability of the licence, and
(c) the GCP database's content and datum.

## 3. OpenStreetMap (OSM)

Sources read:

-   OSM Foundation Licence and Legal FAQ (page last edited 21 November
    2026; states it is not legal advice):
    https://osmfoundation.org/wiki/Licence/Licence_and_Legal_FAQ
-   OSM attribution guide:
    https://www.openstreetmap.org/copyright/attribution-guide
-   OSM tile usage policy: https://operations.osmfoundation.org/policies/tiles/

Findings:

| Claim | Status | Evidence |
|---|---|---|
| Licence ODbL 1.0 | Verified | FAQ §1.1. |
| Commercial use, no data fees | Verified | FAQ §1.3 (any purpose); §1.5 "There are NO copyright, licence, usage or other fees" for the data; §1.13 no fee even for commercial use, with conditions. |
| Attribution required | Verified | FAQ §1.4 "Yes!"; attribution guide: credit OpenStreetMap and make clear the data is under the ODbL. |
| Share-alike for distributed data and derivative databases | Verified | FAQ §1.7: data or derivative databases made available to others must stay under the ODbL; produced works may use other terms (§1.7.1); private or internal use is not public use. |
| Comparing own data against OSM does not trigger share-alike | Verified, conditional | FAQ section 4, "Can I use OSM data and OpenStreetMap-derived maps to verify my own data without triggering share-alike?": "Yes, provided that you are only comparing and do not copy any OpenStreetMap data" — "compare but not take!". Any resulting correction should come from one's own observation or a non-OSM source. |
| Public tile service not a production dependency | Verified | Tiles "are not free and not intended for commercial use" (FAQ §1.5); best effort, no SLA, "access may be withdrawn at any point" for commercial services; no offline use or bulk download. |
| Positional accuracy | **Not stated** | No accuracy statement on the pages read; accuracy varies by feature and contributor. |

Open question: the FAQ does not say whether recording a numeric difference
(offset or distance) measured against OSM coordinates counts as "copying".
Recording only our own measurements and results, never OSM coordinates,
is the conservative reading; confirm before storing OSM-derived values.

Cautions: OSM is not an authoritative survey; every feature must be
checked for identity and physical-point correspondence; its source imagery
or traces may themselves be offset. OSM is best treated as a cross-check,
not a sole reference.

Zero-cost assessment: **suitable as a free cross-check** under "compare but
not take", with attribution where OSM-derived maps are shown. Not suitable
as a sole independent reference without documented positional accuracy.
Do not use the public tile service in production.

## 4. Chinese national geographic data

Candidates investigated: Tianditu (天地图) and the National Geomatics
Center of China public data service (全国地理信息资源目录服务系统,
webmap.cn).

Access results:

-   https://www.tianditu.gov.cn/ — HTTP 418, no content.
-   https://console.tianditu.gov.cn/ — host did not resolve.
-   http://lbs.tianditu.gov.cn/ — connection refused.
-   https://www.webmap.cn/ — HTTP 200 but no readable content (likely
    rendered by JavaScript).

Nothing was verified about: free or paid access, registration
requirements (for example Chinese identity or phone verification),
commercial-use rights for a foreign commercial app, quotas, coordinate
system (national data is commonly CGCS2000; equivalence to WGS-84 at the
required accuracy was not verified), scale and positional accuracy, or the
regulatory position on publishing or converting precise coordinates
(Surveying and Mapping Law, map review).

Zero-cost assessment: **unsuitable until established.** Free access,
commercial-use rights and datum cannot be confirmed from official
sources. Do not assume free access or WGS-84 coordinates. Small-scale
public datasets are unlikely to provide entrance-level reference points.

## 5. Summary

| Candidate | Zero cost | Commercial licence | Datum | Point-level accuracy | Assessment |
|---|---|---|---|---|---|
| Copernicus Sentinel-2 GRI | Likely (CDSE access terms not yet read) | Permitted uses cover it; "commercial" not explicit | WGS-84 UTM for L1C (GCP datum unverified) | Imagery better than 6 m; picking on 10 m pixels adds error | Potentially suitable, after confirmation |
| OpenStreetMap | Yes (data) | Yes, ODbL with attribution and share-alike | WGS-84 | Variable, undocumented | Cross-check only ("compare but not take") |
| Chinese national data | Not established | Not established | Not established (likely CGCS2000) | Not established | Unsuitable until established |
| LDDGO | Free web use within limits; paid API | No licence published | n/a | n/a | Algorithm comparison only (concept A); not a reference source, not a production dependency |

## 6. Unresolved questions

1.  CDSE: registration requirements, cost and quotas for GRI L1C tiles,
    GCP collections and the S3 bucket.
2.  GRI GCP database: format, datum (WGS-84 or ITRF), density near
    Chengdu and Emei, per-point accuracy, and whether points are surveyed
    or image-derived.
3.  Confidence level of the "better than 6 m" GRI figure; China coverage
    and cloud near the eight locations.
4.  Explicit confirmation that the Sentinel licence covers commercial use
    of derived reference coordinates (and the CDSE terms' wording on
    derivative works noted in Stage 2.4).
5.  Whether recording numeric differences against OSM coordinates counts
    as copying under the ODbL.
6.  Chinese national data: access, cost, commercial rights, datum
    (CGCS2000 vs WGS-84) and the regulatory position, from a network that
    can reach the official sites.
7.  The exact physical reference point for each of the eight locations,
    which no source can supply until it is defined.

No GRI data has been downloaded or processed, no OSM coordinates have been
collected, and no validation status has changed.
