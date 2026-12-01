# Merbyte TravelApp (TripTrace) — Project Tracker

Last updated: Task A3 (2026-12-02). Created in Stage 14C; no earlier
tracker existed in the repository or its Git history. Rules:
`AGENTS.md`. Architecture and evidence: `docs/map-provider-architecture.md`.

Repository state: branch `main`. Stage 13–16D work was committed in
`9b9db62` and `4f83699`; the GCJ-02 validation documents and Tasks A, A2
and A3 are committed together after `4f83699` (Task A3 closure). The
Stage 4B screenshots (`docs/gcj02-stage-4b-screenshots/`) are kept
locally and not committed (imagery redistribution terms not cleared).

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
| Stage 17 | WGS-84 / GCJ-02 conversion validation | In progress as the eight-location programme: register, reference-source assessment and LDDGO comparison done; Measurement A (independent WGS-84 references) not started; no location Verified |
| Stage 4B | Google Maps layer behaviour in mainland China (Road/Satellite/Hybrid vs GCJ-02/WGS-84) | Completed (visual, ±50 m; `docs/gcj02-stage-4b-google-layer-validation-report.md`) |
| G1/G2 | Google Places coordinates in mainland China (LG V40) | Completed: GCJ-02-like for Plaza Central; adopted as application policy, not a proven datum (`docs/gcj02-google-places-coordinate-investigation.md`) |
| Task A / A2 | Google Road/Satellite/Hybrid layers and layer-specific placement; camera, layer-control and persistence refinements; documentation | Completed |
| Task A3 | LG V40 device verification, NAVER opt-in build correction, six map-button visual states | Completed (see below) |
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
| Live Map Search layout | Provider buttons and map fixed (emulator measurements, Stage 16B.3; owner-reported pass on the S22, Stage 16D); Google layer-button row added (Task A) |
| Google Maps Road / Satellite / Hybrid (Android) | Working (LG V40, Task A3); mainland-China results: Road/Hybrid original GCJ-02, Satellite converted WGS-84 |
| Map button visual states | Working (LG V40, Task A3): selected Primary/white, available green/black, disabled grey/black |
| WGS-84 / GCJ-02 conversion | Used for display only (Google Satellite pin for GCJ-02 places; WGS-84 places on AMap). Mainland-China Google Places results are treated as GCJ-02 (policy). Accuracy not validated |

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

## Task A3 — LG V40 device verification (2026-12-02)

Details, screenshots and the button-state table:
`docs/task-a3-android-device-test/README.md`.

-   Signed Android Release build with `-p:MerbyteNaverApiHubPrototype=true`:
    0 errors; `MERBYTENAVER002` appeared. The earlier Task A/A2 APKs had
    been built without the opt-in, so NAVER reported "not configured";
    the opt-in is now mandatory for signed Release builds (`AGENTS.md`
    section 8.1, step 1a).
-   APK signing verification PASS 9/9 (Merbyte SHA-1
    `CE:04:DE:56:C0:91:61:4A:5F:C5:1D:83:03:D4:35:76:80:62:41:AD`). Both
    NAVER API HUB manifest values present and non-empty (values never
    printed).
-   Installed with `adb install -r` on the LG V40 (LM-V405, Android 10);
    app data and the AMap consent were preserved.
-   PASS: NAVER Local Search and NAVER map display; Google Road,
    Satellite and Hybrid regression (Plaza Central pins and notices,
    camera moves only when the pin moves); AMap display with the Plaza
    Central marker on AMap's 中环广场; six map-button states.
-   Button styling passed after fixing an initial Android state-refresh
    defect (re-enabled buttons stayed grey with an `IsEnabled`-based
    style trigger; states now come from ViewModel properties).
-   Scratch harnesses (outside the repository): coordinate 29/29,
    ViewModel 35/35. No crashes or ANRs.
-   Earlier Task A3 run (same day, before the opt-in build): Road,
    Satellite, Hybrid, repeated switching (pixel-identical results),
    camera, AMap, persistence, Hong Kong and Singapore regressions all
    passed.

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
| 12 | NAVER Local Search relevance: "Gyeongbokgung Palace, Seoul" returned nearby businesses (for example 유니크피스) rather than the palace (Task A3). Investigate query construction, sorting (`sort=random`) and result relevance; the search implementation was not changed | Owner approval |
| 13 | iOS build and runtime verification (Task A/A2/A3 iOS code is source-level only; the iOS build stops at XBD002) | Mac/Xcode environment |
| 14 | Device verification that a non-default zoom is preserved on a Google layer switch (adb could not produce zoom gestures) | Manual device test |
| 15 | Dark-mode contrast of the map buttons (selected uses `PrimaryDark` with white text) | Device test in dark mode |
| 16 | Measurement A for the eight GCJ-02 locations (independent WGS-84 references; plan in the Stage 4B report, section 13) | Owner approval; reference sources |

Other open items: `IMapProviderResolver.Resolve("CN")` still throws (no
AMap `IMapProvider`; not used by live search); iOS has no NAVER SDK
binding or credential sources; the AMap Web Services key is unused; the
Home page and demo pages still use fixtures; NAVER Maps shows one marker
at a time; the 3 km NAVER relevance radius is a fixed prototype value;
the `MERBYTENAVER002` build warning says "never distribute", which does
not match the owner-authorised founder distribution; the app label and
icon are still the template's ("TravelApp", default icon); opt-in build
outputs in `bin/` and `obj/` contain the NAVER Client Secret.
