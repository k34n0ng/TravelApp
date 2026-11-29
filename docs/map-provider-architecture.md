# Map Provider Architecture — Merbyte TravelApp (TripTrace)

Status as of Stage 16C (2026-11-29). Authoritative rules are in
`AGENTS.md` sections 7.3 (routing and fallback), 7.4 (AMap
map-rendering-only restriction) and 8.2 (NAVER API HUB prototype
credentials). This document records the design, the implementation and
the validation evidence behind them. Stage status is in
`docs/project-tracker.md`.

Most of this work is uncommitted in the working tree on `main`
(HEAD `21ba9e1`).

## 1. Providers

| Destination | Discovery | Displayed results | Map provider |
|---|---|---|---|
| South Korea (`KR`) | Google Places | NAVER API HUB Search Local (fallback: Google Places) | NAVER Maps (fallback: Google Maps) |
| Mainland China (`CN`) | Google Places | Google Places (AMap search disabled, section 6) | Google Maps; AMap map on request |
| All other countries | Google Places | Google Places | Google Maps |

Country policy: `Services/MapProviderResolver.cs` (`CN` → AMap,
`KR` → NAVER, anything else → Google).

## 2. Live destination search flow

Entry point: `LiveMapSearchViewModel.PerformSearchAsync` →
`IDestinationSearchService` (`RoutedDestinationSearchService`,
registered in `MauiProgram.cs`).

```mermaid
flowchart TD
    Q[User query] --> G[Google Places Text Search]
    G -->|error / 403 / not configured| GE[Report Google discovery failure.<br/>No local provider called.]
    G -->|0 results| GN[Report no Google results.<br/>No local provider called.]
    G -->|results| C{Top result's structured country}
    C -->|missing| CU[Google results; note: no local search]
    C -->|other| GG[Google result on Google Maps]
    C -->|KR| N[NAVER API HUB Search Local<br/>original query]
    N -->|not configured / 401 / HTTP error / 429 / timeout / bad JSON| NF[Google Places fallback,<br/>labelled, on Google Maps]
    N -->|no usable result, or none within 3 km of Google's top result| NF
    N -->|results within 3 km| NM[NAVER results, nearest first,<br/>on NAVER Maps]
    C -->|CN| A{AMapCapabilities.PoiSearchEnabled}
    A -->|false - current| AF[Google Places fallback,<br/>labelled, on Google Maps]
    A -->|true - future, needs approval| AS[AMap POI search]
    AS -->|results| AM[AMap result on AMap]
    AS -->|unavailable / declined / failed / no match| AF
    AF -.->|user taps AMap button| AV[Same Google result on the AMap map:<br/>display copy converted WGS-84 to GCJ-02,<br/>pin labelled approximate]
```

Key behaviours (source of truth: `RoutedDestinationSearchService.cs`,
`NaverPlaceSearchService.cs`, `LiveMapSearchViewModel.cs`):

-   Google Places runs first for every search. Discovery errors and zero
    results return before any local provider is considered.
-   The destination country is the top Google result's `country`
    address component (`shortText`, normalised to ISO 3166-1 alpha-2 in
    `GooglePlacesDestinationSearchService`). Results from several
    countries: local search follows the top result and the countries
    are listed in the status (no selection UX yet).
-   Local results replace Google's results for their country only when
    the local provider actually returned usable results. Otherwise the
    Google results stay as an explicit fallback with a status notice.
-   Search source and map provider are separate. `MapPlace.SearchSource`
    records the provider whose search produced each place; it is set by
    the router (and by `NaverPlaceSearchService`) and copied unchanged
    into display copies. `LiveMapSearchViewModel.ResolveMapProvider`
    shows a result on NAVER Maps or AMap only if that provider's own
    search produced it; every other result, including fallbacks, is
    shown on Google Maps.
-   The UI shows `Search source` (with "(fallback: AMap/NAVER did not
    provide this result)" where applicable), `Destination map provider`
    and `Map`.

## 3. Coordinate systems

| Source / target | Coordinate system | Status |
|---|---|---|
| Google Places results | WGS-84 (`MapPlace` default) | Google documentation |
| Google Maps display | WGS-84 | Google documentation |
| NAVER Search Local results | WGS-84; `mapx` = longitude, `mapy` = latitude, strings of degrees × 10^7 | WGS-84 documented by NCP; the × 10^7 scale is not documented and was verified (section 4.3) |
| NAVER Maps display | `LatLng(latitude, longitude)` in decimal degrees ("geographic coordinate system") | WGS-84 not stated explicitly in the SDK guide; NAVER result pins land on NAVER's own map labels |
| AMap POI search results (dormant) | tagged GCJ-02 | Not stated in AMap's overseas documentation; unverified |
| AMap map display | GCJ-02 assumed for AMap-native results | Handler draws camera and marker only for `Provider = AMap` and `CoordinateSystem = Gcj02` |

Conversions happen only for display, only through the existing
`ICoordinateConversionService`, and never modify the source result:

-   NAVER results: no conversion (no GCJ-02).
-   AMap-sourced GCJ-02 result shown on Google: GCJ-02 → WGS-84
    (pre-existing path; not exercised while AMap search is disabled).
-   Google WGS-84 result shown on the AMap map (owner-approved,
    Stage 14B): WGS-84 → GCJ-02. The display copy is renamed
    "… (approximate, converted)" and the status states that the
    conversion is not independently verified.

The WGS-84 ↔ GCJ-02 conversion has not been validated against trusted
reference points (see tracker; Stage 17).

## 4. NAVER

### 4.1 Rendering

NAVER Maps Android SDK 3.24.0 (`TravelApp.NaverMaps.Android`). Client ID
`NaverMapsAndroidClientId` from `GoogleMaps.Local.props` → manifest
`com.merbyte.travelapp.NAVER_MAPS_CLIENT_ID`. `NaverMapViewHandler`
draws one marker for the selected result (`new LatLng(latitude,
longitude)`, caption = place name) and centres the camera on it.
Selecting another result moves the marker; several pins at once are not
supported by the current control.

### 4.2 Search: NAVER API HUB Search Local (Stage 16B, prototype)

`Services/NaverPlaceSearchService.cs`, called only by
`RoutedDestinationSearchService.SearchNaverAsync` after Google has
identified `KR`:

-   `GET https://naverapihub.apigw.ntruss.com/search/v1/local?query=<UTF-8, URL-encoded user query>&display=5&start=1&sort=random&format=json`
    (documented: `display` 1–5, `sort` `random` | `comment`, `format`
    `json` | `xml`; daily Search API quota 25,000 calls shared across
    NAVER Search APIs).
-   Headers `X-NCP-APIGW-API-KEY-ID` (API HUB Client ID) and
    `X-NCP-APIGW-API-KEY` (Client Secret), from
    `INaverApiHubCredentialProvider` (Android: manifest meta-data,
    present only in opt-in builds; `AGENTS.md` section 8.2). These are
    different from the NAVER Maps SDK client ID.
-   Errors: not configured → "not configured"; 401 → failure, and the
    service is not called again in that app session; 429 → quota
    failure; other HTTP errors, timeouts (10 s) and malformed JSON →
    failure. All lead to the Google Places fallback. Only status codes
    and NAVER error codes are logged, never credentials or headers.
-   Mapping: `title` (HTML tags removed, entities decoded) → `Name`;
    `roadAddress` → `Address` (`address`, the lot-number address, as
    fallback, otherwise kept as `LocalAddress`); `category` →
    `Category`; `mapx`/`mapy` → `Location`; `CountryCode = "KR"` (NAVER
    Search Local is South Korea's domestic directory, and only
    coordinates inside South Korea are accepted); `Provider` and
    `SearchSource` = NAVER. `link` (business website) and
    `description` are not stored (no model field / usually empty). No
    place ID, rating or telephone is set (NAVER returns none).
-   Relevance (in the router): NAVER matches keywords, so it also
    returns same-name businesses elsewhere. Results are kept only within
    3 km of Google's top result and ordered by distance; the Google
    result is used only as context and its data is never copied into a
    NAVER result. If none qualify, the Google fallback is used and the
    status says why. The 3 km radius is a fixed prototype choice.

### 4.3 Coordinate validation

-   Stage 16A raw responses: `mapx`/`mapy` are JSON strings of digits,
    for example Gyeongbokgung `"1269770162"` / `"375788408"`.
-   ÷ 10^7 compared with Wikidata: Gyeongbokgung ≈ 118 m, Seoul Station
    ≈ 73 m apart (both within the site); swapping the axes would place
    the points far outside Korea.
-   On the physical device (Stage 16B), every NAVER pin landed on
    NAVER's own map label for the place (경복궁, 서울역(고속철도),
    N서울타워, 경복궁 관훈점, 명동 주민센터).
-   The parser accepts digits only and rejects positions outside South
    Korea, so an unexpected format is dropped rather than drawn.

### 4.4 iOS

No NAVER API HUB credential source on iOS (searches would use the Google
fallback), and the iOS `NaverMapViewHandler` references `NMapsMap`,
for which no binding exists, so an iOS build is expected to fail. iOS
has not been built.

## 5. Live Map Search page layout (Stage 16B.3)

`Views/LiveMapSearchPage.xaml`: `RowDefinitions="Auto,4*,Auto,5*"`.

-   Row 0: search entry, activity indicator (fixed slot, spins only
    while busy) and Search button.
-   Row 1 (star): dynamic content, split into a scrolling message area
    (status and fallback notices, country, search source, destination
    map provider, map) and the scrolling result list.
-   Row 2: Google / NAVER / AMap buttons (single-line, constant height).
-   Row 3 (star): the fallback Google map and `MapHostView`.

Because the only content-sized rows have constant height, dynamic
content cannot move the provider buttons or the map. The activity's
soft-input mode is not declared (Android default); behaviour with a full
on-screen keyboard has not been validated on a physical device.

## 6. AMap

### 6.1 Map-rendering-only restriction

AMap is a map-rendering provider only; it is not a full AMap
integration. Implemented: SDK initialisation needed for display, map
tiles, roads and Chinese labels, camera, zoom and a marker, with
WGS-84 → GCJ-02 preparation of approximate pins. Not implemented and
prohibited: POI search (dormant code, disabled), geocoding and reverse
geocoding, routing and navigation, location services, Web Services and
any other AMap service.

`Services/AMapCapabilities.cs`: `MapRenderingEnabled => true`,
`PoiSearchEnabled => false`. Enforced in the invocation path:

-   `RoutedDestinationSearchService.SearchAMapAsync` returns a
    "not performed … AMap search is disabled" notice before any
    availability check, consent prompt or search call.
-   `AMapDestinationSearchService.SearchAsync` throws
    `DestinationSearchNotConfiguredException` at entry, before consent or
    any SDK call.

The POI search implementation (`AMapDestinationSearchService*`) is kept
dormant. No AMap location, geocoding, routing or Web Services code exists;
`IAMapWebServiceCredentialProvider` is registered but never used for a
request. AMap is never used for South Korea.

Availability (`IAMapAvailability`) is separate from permission:
`IsSupported` (map rendering: ARM64 process, map library installed, key
configured), `IsSearchSupported` (search: key configured; the search JAR
needs no native library), `IsAvailable` (`IsSupported` plus consent).
The AMap privacy consent flow (`MapPrivacyConsentService`) is
unchanged and required before the map is shown. Observed in Stage 15:
the AMap native map library is loaded into the process at app start-up
(before consent); AMap SDK activity starts only after consent. Not yet
investigated.

### 6.2 Why explicit packaging was introduced

The AMap Maven artifact `com.amap.api:3dmap-location-search`
`11.2.100_loc11.2.100_sea9.8.1` is a plain JAR. Its native libraries
(`lib/arm64-v8a/libAMapSDK_MAP_v11_2_100.so`, `libapssdk.so`, and the
armeabi-v7a copies) and its 213 Android assets (`assets/…`, 8.1 MB,
including `amap_resource1_0_0.png` and `map_assets/`) are only Java
resources. .NET for Android registers neither as native libraries nor
as Android assets (the app's `libraryimports.cache` lists only NAVER's
`libnavermap.so`). They reached the APK only when the packager copied
the JAR's Java resources, which was intermittent:

| Release build | Trigger | AMap map library |
|---|---|---|
| 25 Nov | code only | missing |
| 27 Nov | `GoogleMaps.Local.props` changed | present (with armeabi-v7a) |
| 29 Nov 17:28 | `GoogleMaps.Local.props` changed | present |
| 29 Nov 18:26 (Stage 14A) | code only | missing |

Without the assets, the AMap map view initialises but renders black
(`FileNotFoundException: amap_resource1_0_0.png`). Embedding the library
in the binding's AAR was tried first; the app's incremental
library-import cache did not pick it up, so the app declares the files
directly.

### 6.3 Implementation

`TravelApp.AMap.Android/TravelApp.AMap.Android.csproj`:

-   `AMapSdkMavenVersion` (single source for the pinned version) and
    `AMapMapNativeLibrary` = `libAMapSDK_MAP_v11_2_100.so`.
-   Target `MerbyteExtractAMapNativeLibraries` (before `BeforeBuild`,
    incremental on the JAR) with inline tasks `MerbyteExtractArchiveEntry`
    and `MerbyteExtractArchiveFolder`: extracts only
    `lib/arm64-v8a/libAMapSDK_MAP_v11_2_100.so` and `assets/**` from the
    JAR into `obj\amap-native\` (with path-escape protection). Fails if
    the JAR is missing or no assets are found.

`TravelApp/TravelApp.csproj` (Release, Android only):

-   `AndroidNativeLibrary` for
    `..\TravelApp.AMap.Android\obj\amap-native\arm64-v8a\libAMapSDK_MAP_v11_2_100.so`
    (ABI from the folder name).
-   `AndroidPackagingOptionsExclude` for `lib/armeabi-v7a/*.so` and
    `lib/arm64-v8a/libapssdk.so` (AMap location; not permitted).
-   Target `MerbyteCheckAMapNativeLibrary` (after
    `ResolveProjectReferences`, not design-time): fails with
    `MERBYTEAMAP001` if the library is missing; adds the extracted
    assets as `AndroidAsset` with `LogicalName` preserving their path
    under `assets/`; fails with `MERBYTEAMAP002` if no assets were found.

### 6.4 Packaging validation

Stage 14B builds 6 (full) and 7 (incremental), and every later Release
APK checked (Stages 16B, 16B.1, 16B.3): map library once, 213/213 AMap
assets, no `libapssdk.so`, no armeabi-v7a. Stages 16B.1 and 16B.3 also
confirmed `arm64-v8a` as the only ABI.

### 6.5 Known limitations

-   The JAR path assumes the observed .NET for Android Maven cache
    location (`%LOCALAPPDATA%\dotnet-android\MavenCacheDirectory\…`); no
    property for it is documented. On a fresh machine the first build
    may fail before the Maven download completes.
-   The app references the binding project's `obj` folder (cross-project
    coupling).
-   `AndroidPackagingOptionsExclude` removing JAR Java-resource copies
    was verified empirically but is not documented by Microsoft.
-   Full and incremental packaging produce APKs of different sizes
    (about 47.5 MB vs 47.0 MB) with identical entries (not investigated).

## 7. Validation evidence

| Stage | Environment | Evidence |
|---|---|---|
| 14A | x86_64 emulator, API 36 | SG, KR fallback, CN fallback, zero results, other country behaved as specified |
| 14B | x86_64 emulator (ARM translation) | AMap rendering (tiles, labels, logo, camera, zoom); ARM64 AVD cannot run on the x86_64 host |
| 15 | Samsung Galaxy S22 Ultra (SM-S908E, arm64-v8a, Android 16) | Native ARM64 AMap rendering, consent flow, zoom, converted pin; Google Maps and the KR/CN fallbacks; no prohibited AMap activity in logcat |
| 16A | Standalone script (not the app) | NAVER API HUB Search Local: HTTP 200, 5 items each for 경복궁, 명동, 서울역; all documented fields present |
| 16B | S22 Ultra, opt-in APK | Genuine NAVER results on NAVER Maps (Gyeongbokgung Palace, Seoul Station, N Seoul Tower, 경복궁, 명동); relevance filter; result selection; fallbacks for not configured, no NAVER match and zero Google results; SG/FR/CN regressions; no credentials in logcat |
| 16B.2 | Read-only | Endpoint, headers and parsing verified in code; founder APK = build APK by SHA-256; no HTTP-level capture of the app's requests |
| 16B.3 | x86_64 emulator, opt-in founder APK | Layout stable in all tested states; Seoul Station returned from NAVER on NAVER Maps |

Not tested: Google discovery failure (errors other than zero results),
NAVER authentication/HTTP error/timeout/malformed-JSON fallbacks, the
case where every NAVER result is beyond 3 km, full on-screen keyboard
behaviour on a physical device, and the Stage 16B.3 APK on a physical
device.
