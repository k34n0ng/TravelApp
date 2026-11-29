# Merbyte TravelApp (TripTrace) — Project Tracker

Last updated: Stage 16C (2026-11-29). Created in Stage 14C; no earlier
tracker existed in the repository or its Git history. Rules:
`AGENTS.md`. Architecture and evidence: `docs/map-provider-architecture.md`.

Repository state: branch `main`, HEAD `21ba9e1`. The work from Stage 13
onwards (and the earlier AMap prototype work) is uncommitted in the
working tree. Nothing has been committed or pushed since `21ba9e1`.

## Stages

| Stage | Description | Status |
|---|---|---|
| Stage 13 | Provider routing architecture review (read-only) | Completed |
| R1 | Routing and error-handling fixes (Google-first, no China inference from Google failures) | Completed; compiled and runtime-tested in Stage 14A |
| R2 | NAVER search research | Completed; superseded by Stages 16A/16B |
| R3 | NAVER search implementation | Done as a prototype in Stage 16B (client-side credentials, no backend) |
| R4 | AMap search/rendering availability split and packaging investigation | Completed; packaging fixed in Stage 14B |
| Stage 14A | Provider fallback implementation and Release validation | Completed (Google discovery failure not tested) |
| Stage 14B | AMap map-only restriction and deterministic packaging | Completed; native ARM64 validated in Stage 15 |
| Stage 14C | Project baseline and architecture documentation | Completed |
| Stage 15 | Native ARM64 AMap rendering validation | Completed on Samsung Galaxy S22 Ultra (see below) |
| Stage 16 | NAVER Local Search integration (backend required) | Stopped: no backend; superseded by the owner's prototype decision in Stage 16B |
| Stage 16A | Standalone NAVER API HUB Search Local verification | Completed |
| Stage 16B | Genuine NAVER API HUB Search Local integration | Completed (prototype; some fallbacks untested) |
| Stage 16B.1 | Signed founder-distribution Release APK, NAVER opt-in | Completed |
| Stage 16B.2 | Read-only implementation and APK verification | Completed (no HTTP-level runtime capture) |
| Stage 16B.3 | Live Map Search layout stabilisation and signed Release APK | Completed |
| Stage 16C | Documentation and prototype baseline update | Completed |
| Stage 16D | Physical-device validation of the Stage 16B.3 APK (Samsung Galaxy S22 Ultra) | Passed — reported by the owner (manual test, not performed or independently verified by the agent) |
| Stage 17 | WGS-84 / GCJ-02 conversion validation | Not started (needs approval) |
| AMap additional capabilities | POI search and other services | Blocked (awaiting AMap sales response and owner approval) |

## Current capability status

| Capability | Status |
|---|---|
| Google Places discovery (Android) | Working (Key B, obtained 27 Nov; the key itself is local configuration only) |
| Google Maps rendering (Android) | Working |
| South Korea → NAVER API HUB Search Local on NAVER Maps | Working in opt-in builds (S22, Stage 16B; emulator, Stage 16B.3). Prototype: Client Secret embedded in the APK |
| South Korea → Google Places fallback on Google Maps | Working for: NAVER not configured, no usable NAVER match (Stage 16B). Not tested: NAVER 401/HTTP error/timeout/malformed JSON, all results beyond 3 km |
| Mainland China → Google Places fallback on Google Maps | Working (Stages 14A–16B) |
| AMap map rendering (Android) | Working natively on ARM64 (S22, Stage 15) and under ARM translation on the emulator. AMap is a map-rendering provider only; it is not a full AMap integration |
| AMap POI search | Dormant code, disabled at the capability, router and service levels (map-only restriction); never run |
| AMap geocoding/reverse geocoding, routing/navigation, location, Web Services | Not implemented and prohibited |
| NAVER Maps rendering (Android) | Working (single selected-result marker) |
| Live Map Search layout | Provider buttons and map fixed (emulator measurements, Stage 16B.3; owner-reported pass on the S22, Stage 16D) |
| WGS-84 / GCJ-02 conversion | Used for display (Google CN result on AMap); accuracy not validated |

## GCJ-02 conversion foundation (history)

-   Written 9–10 Nov and committed 15 Nov in `49279d3`, before Key B
    was obtained: `CoordinateSystem` metadata and `MapPlace.WithLocation`;
    `ICoordinateConversionService` / `CoordinateConversionService` with
    synchronous `ConvertWgs84ToGcj02` and `ConvertGcj02ToWgs84` (inverse
    by fixed-point iteration); mainland-China coverage
    (`IGcj02CoverageRegion` / `RectangleGcj02CoverageRegion`); and the
    15-location `ChinaTestLocationDataset`, which is placeholder data
    (names and cities only, no coordinates) and is not registered in DI.
    Documented in `21ba9e1` (`AGENTS.md` section 13.2).
-   Stage 14B (29 Nov): the conversion service is registered in
    `MauiProgram.cs` and used only to prepare an approximate GCJ-02 pin
    when a Google WGS-84 China result is shown on the AMap map
    (`LiveMapSearchViewModel`, display copy via `CopyForProvider`).
-   Not done: no tests, no validation against reference coordinates, no
    conversion page, no async conversion API. Continuation: Stage 17.
| iOS | Not built; live search, AMap and NAVER not available on iOS |

## Stage 15 evidence (native ARM64 AMap)

-   Device: Samsung Galaxy S22 Ultra (SM-S908E), arm64-v8a, Android 16 /
    API 36; no native bridge (not translated).
-   Stage 14B APK (SHA-256 `F363FA4A…5B36903`, signing PASS 9/9)
    installed as an update; app runs as arm64-v8a.
-   PASS: AMap initialisation after the normal consent dialog, tiles,
    roads, Chinese labels, AMap logo and zoom controls, camera, zoom,
    converted Chengdu pin (display only; accuracy unverified); Home and
    SG Google Maps; KR and CN Google fallbacks; no crash or AMap
    authentication errors; no prohibited AMap activity in logcat.
-   Observation: `libAMapSDK_MAP_v11_2_100.so` is loaded at app start-up,
    before consent (alongside `libnavermap.so`); AMap SDK activity starts
    only after consent. Not investigated.

## Stage 16A — standalone NAVER API HUB verification

-   Credentials `NaverApiHubClientId` / `NaverApiHubClientSecret` found in
    `GoogleMaps.Local.props` (values never printed).
-   Endpoint, headers and parameters confirmed against the NCP API
    guide (`naver-api-hub-search-local`).
-   Queries 경복궁, 명동, 서울역 (`display=5`): HTTP 200, authenticated,
    valid JSON, 5 items each, all documented fields present. Keyword
    matching returns same-name businesses (for example 경복궁 restaurants).
-   `mapx`/`mapy`: JSON strings of digits, apparently WGS-84 degrees
    × 10^7 (documentation states WGS-84 only). 3 of 6 requests were
    sent with garbled queries because of a script encoding error and
    rerun once.

## Stage 16B — NAVER API HUB Search Local integration

-   `NaverPlaceSearchService` calls Search Local; credentials via
    `INaverApiHubCredentialProvider` from manifest meta-data, embedded
    only with `-p:MerbyteNaverApiHubPrototype=true`.
-   Google-first discovery and structured country detection unchanged;
    NAVER runs only for `KR`; 3 km relevance filter against Google's top
    result; Google fallback otherwise; AMap restriction unchanged.
-   Coordinates: `mapx` = longitude, `mapy` = latitude, ÷ 10^7, no
    GCJ-02. Verified against Wikidata (Gyeongbokgung ≈ 118 m, Seoul
    Station ≈ 73 m) and NAVER map labels on the device.
-   S22 tests PASS: Gyeongbokgung Palace, Seoul Station, N Seoul Tower,
    경복궁 (3 distant same-name results filtered), 명동, result selection;
    fallbacks for not configured, no NAVER match, zero Google results;
    SG/FR/CN regressions; AMap still renders. No credentials in logcat or
    in the credential-free build outputs.

## Stage 16B.1 — founder-distribution APK

-   `artifacts/founder-distribution/TripTrace-Founder-Prototype-16B1.apk`
    (Git-ignored), SHA-256
    `0B6EA29D6EFB7C21547DC603FAF1F9E71F3AC9FE9B8159FF1DF3143F03C26EEF`,
    47,506,210 bytes.
-   Release, Merbyte-signed, signing verification PASS 9/9, arm64-v8a
    only, NAVER API HUB opt-in enabled (credentials present and matching
    the props), AMap map library and 213/213 assets, no `libapssdk.so`.
    No credentials in the build log.

## Stage 16B.2 — read-only verification

-   Endpoint `GET https://naverapihub.apigw.ntruss.com/search/v1/local`,
    headers `X-NCP-APIGW-API-KEY-ID` / `X-NCP-APIGW-API-KEY`, parameters
    and parsing verified in code; no fixture in the live search path.
-   The founder APK and the build APK were byte-identical (SHA-256).
-   Runtime HTTP request capture was not performed; runtime use is
    supported by indirect evidence (Stage 16B displayed text matching
    the Stage 16A API responses, and the credential-free build falling
    back to Google).
-   The NCP usage dashboard showed 22 NAVER Search calls during
    November 2026. The standalone Stage 16A script made 6 requests in
    the same period, so not all 22 calls can be attributed to TripTrace.

## Stage 16B.3 — layout stabilisation and signed APK

-   `Views/LiveMapSearchPage.xaml` only: rows `Auto,4*,Auto,5*`; status
    messages and result list in one star-sized region with separate
    scrolling areas; activity indicator in a fixed slot in the search
    row; provider buttons and map no longer displaced by dynamic
    content.
-   Debug build compiled (compile check only). Layout validated on the
    x86_64 emulator with the Release APK (owner-approved): buttons and
    map at identical positions for initial, loading, one result,
    several results, KR NAVER results, CN fallback, zero results, NAVER
    no match, provider switching and the emulator's (floating) input
    method. The emulator returned Seoul Station from NAVER on NAVER
    Maps.
-   Founder APK: `TripTrace-Founder-Prototype-16B3.apk`, SHA-256
    `96A789EE9E24536092AC39DFF04B5071608E8E74534403ED15F6711B51D060E1`,
    47,031,955 bytes, signing verification PASS 9/9, arm64-v8a only,
    NAVER opt-in enabled, all credentials present and matching, AMap map
    library and 213/213 assets, no `libapssdk.so`. No credentials in the
    build log.
-   S22 physical-device validation of this APK: see Stage 16D.

## Stage 16D — physical-device validation (owner-reported)

-   The owner installed the Stage 16B.3 APK on the Samsung Galaxy S22
    Ultra and reported that it worked successfully. This was a manual
    test by the owner; the agent did not perform or observe it, and the
    individual checks (for example full on-screen keyboard behaviour or
    each fallback case) are not itemised in this record.

## Outstanding technical work (not started unless stated)

| # | Item | Depends on |
|---|---|---|
| 1 | Itemised device checks not covered by the Stage 16D report, if required (for example full on-screen keyboard, NAVER error fallbacks) | Owner device testing |
| 2 | Validate WGS-84 → GCJ-02 conversion against trusted reference points (Stage 17; see the eight Chengdu test locations, coordinate system unverified) | Owner approval; trusted reference coordinates |
| 3 | Confirm the Merbyte Release SHA-1 is registered for the AMap Android key | AMap console access (rendering without authentication errors is suggestive, not proof) |
| 4 | AMap sales response on POI search entitlement and other capabilities | AMap sales |
| 5 | Backend for NAVER API HUB Search Local (and AMap Web Services) before production; remove the client-side Client Secret | Owner architecture decision |
| 6 | Safe testing of Google discovery failure and NAVER error fallbacks (401, HTTP error, timeout, malformed JSON) | A method that does not change credentials, cloud settings or the network |
| 7 | Optional HTTP-level confirmation of the app's NAVER requests (for example the NCP usage counter before and after one search) | Owner |
| 8 | Selection UX for Google results from several countries | Design decision |
| 9 | Investigate the AMap native library loading before consent | Owner approval |
| 10 | Fresh-machine validation of the AMap packaging extraction | A clean environment |
| 11 | Review the Maven cache path assumption and the cross-project `obj` coupling | — |

Other open items: `IMapProviderResolver.Resolve("CN")` still throws (no
AMap `IMapProvider`; not used by live search); iOS has no NAVER SDK
binding or credential sources; the AMap Web Services key is unused; the
Home page and demo pages still use fixtures; NAVER Maps shows one marker
at a time; the 3 km NAVER relevance radius is a fixed prototype value;
the `MERBYTENAVER002` build warning says "never distribute", which does
not match the owner-authorised founder distribution; the app label and
icon are still the template's ("TravelApp", default icon); opt-in build
outputs in `bin/` and `obj/` contain the NAVER Client Secret.
