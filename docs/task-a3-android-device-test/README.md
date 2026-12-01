# Task A3 — LG V40 Android Device Test

Date: 2026-12-02 (earlier Task A3 run 2026-12-01). Scope: Google Maps
layers (Task A/A2), the NAVER opt-in build correction and the six map-button
visual states. Rules: `AGENTS.md` sections 7.1 and 8.1–8.2. Tracker:
`docs/project-tracker.md`.

## Device and APK

| Item | Value |
|---|---|
| Device | LG V40 ThinQ, model LM-V405, Android 10 (SDK 29), arm64 |
| APK | `TravelApp/bin/Release/net10.0-android/com.merbyte.travelapp-Signed.apk` (Git-ignored build output) |
| Build | `dotnet build TravelApp\TravelApp.csproj -c Release -f net10.0-android -p:MerbyteNaverApiHubPrototype=true` |
| Final APK SHA-256 | `61DC4255C4005894EC0EA2691A07673ECAF317D73A26F0B4E821D4D7A426CFEF` (built 2026-12-02 00:06) |
| Package | `com.merbyte.travelapp` 1.0 (versionCode 1) |

The APK contains the NAVER API HUB Client Secret. It is installed only on
the owner's test device and must not be distributed.

## Build and signing

-   Build succeeded, 0 errors. `MERBYTENAVER002` appeared (opt-in applied).
    The only app-source warning is the pre-existing nullable warning in
    `Controls/MapHostView.cs` (NAVER line).
-   `scripts\Verify-AndroidApkSigning.ps1 -Configuration Release`: PASS 9/9.
    Merbyte certificate SHA-1
    `CE:04:DE:56:C0:91:61:4A:5F:C5:1D:83:03:D4:35:76:80:62:41:AD`, one
    signer, not debuggable.
-   NAVER credentials: both manifest meta-data entries
    (`com.merbyte.travelapp.NAVER_API_HUB_CLIENT_ID`, `..._CLIENT_SECRET`)
    present, non-empty and not unsubstituted placeholders. Values were never
    printed, logged or copied.

Root cause of the earlier "NAVER Local Search is not configured in this
build" message: the Task A and A2 APKs were built without
`-p:MerbyteNaverApiHubPrototype=true`, so the manifest values were empty.
The opt-in is now mandatory for signed Release builds (`AGENTS.md` 8.1,
step 1a).

## Installation and data

-   `adb install -r` succeeded twice (styled build, then the fixed build).
    Nothing was uninstalled or cleared.
-   `firstInstallTime` unchanged (2026-05-04 22:02:37 device time);
    `lastUpdateTime` 2026-12-02 00:07:08. The AMap consent was preserved (no
    prompt when switching to AMap).
-   No crashes or ANRs (crash buffer empty).

## Six map-button visual states

Rules: selected (visible map or active Google layer) = Primary `#512BD4`,
white text; available = green `#66BB6A`, black text; disabled = Gray200,
black text. Selected takes precedence. While AMap or NAVER is shown, the
retained Google layer is not highlighted.

Initial defect (first styled build): the style used an `IsEnabled`
condition, which did not refresh on Android when a command became available
again; after NAVER → Google, NAVER, Satellite and Hybrid stayed grey although
enabled (screenshot 04). Fixed by deriving all three states from ViewModel
properties; re-tested on the device.

Results on the fixed build (background sampled per button; text checked
visually):

| Screenshot | Google | NAVER | AMap | Road | Satellite | Hybrid | Result |
|---|---|---|---|---|---|---|---|
| 05 page opened | Selected | Disabled | Disabled | Selected | Available | Available | Pass |
| 06, 08 NAVER result | Available | Selected | Disabled | Disabled | Disabled | Disabled | Pass |
| 07 NAVER → Google | Selected | Available | Disabled | Selected | Available | Available | Pass (defect fixed) |
| 09 Plaza Central, Road | Selected | Disabled | Available | Selected | Available | Available | Pass |
| 10 Satellite | Selected | Disabled | Available | Available | Selected | Available | Pass |
| 11 Hybrid | Selected | Disabled | Available | Available | Available | Selected | Pass |
| 12 AMap | Available | Disabled | Selected | Disabled | Disabled | Disabled | Pass |
| 13 back to Google | Selected | Disabled | Available | Available | Available | Selected | Pass |

Button dimensions and layout unchanged.

## Functional results

| Test | Result |
|---|---|
| NAVER Local Search, "Gyeongbokgung Palace Seoul": search source NAVER, results shown | Pass |
| NAVER map display (NAVER marker next to Gyeongbokgung) | Pass |
| Google Road / Satellite / Hybrid at Plaza Central (GCJ-02 notices, Satellite converted pin) | Pass |
| Back to Google after AMap: Hybrid retained, map pixel-identical to the earlier Hybrid view | Pass |
| Camera: after panning, Hybrid → Road does not move; Road → Satellite recentres on the moved pin | Pass |
| AMap: Plaza Central pin on AMap's 中环广场, "shown unchanged, treated as GCJ-02" notice | Pass |

Observation (not a Task A3 change): NAVER returned nearby businesses (for
example 유니크피스) rather than the palace itself; relevance is tracked as
outstanding work.

Earlier Task A3 run (2026-12-01, APK without the NAVER opt-in): Road,
Satellite and Hybrid; 15 rapid switches with pixel-identical results;
camera behaviour; AMap; layer persistence across searches and provider
switches; Hong Kong and Singapore (same coordinate on all layers, no
conversion) all passed. Those screenshots are not in the repository.

## Harnesses

Scratch projects outside the repository (no test project is approved):
coordinate harness 29/29; ViewModel harness (real `LiveMapSearchViewModel`
with fake services, including 8 button-state checks) 35/35.

## Not tested

-   iOS (not built; the iOS build stops at XBD002).
-   Preservation of a non-default zoom on a layer switch (adb could not
    produce zoom gestures; verified at the default zoom only).
-   Dark-mode contrast of the map buttons.
-   Persistence of the selected layer beyond the page lifetime.

## Screenshots

Screenshots 01–04 are from the first styled build (with the defect);
05–16 are from the fixed final build.

| File | Content |
|---|---|
| `01-open-google-selected-road-selected.png` | Page opened (first build) |
| `02-naver-local-search-result-naver-selected.png` | NAVER search result on the NAVER map (first build) |
| `03-naver-result-on-google-google-selected.png` | NAVER → Google, defect visible (first build) |
| `04-FAILED-enabled-buttons-still-grey-after-naver-to-google.png` | Defect re-captured: enabled buttons grey |
| `05-fixed-open-google-road-selected.png` | Page opened (fixed build) |
| `06-fixed-naver-selected-local-search-result.png` | NAVER search result, NAVER selected |
| `07-fixed-naver-to-google-google-selected.png` | NAVER → Google, defect fixed |
| `08-naver-map-display-naver-selected.png` | NAVER map display |
| `09-google-selected-road-selected-plaza-central.png` | Plaza Central, Road |
| `10-satellite-selected-plaza-central.png` | Plaza Central, Satellite |
| `11-hybrid-selected-plaza-central.png` | Plaza Central, Hybrid |
| `12-amap-selected-plaza-central.png` | Plaza Central on AMap |
| `13-back-to-google-hybrid-retained.png` | Back to Google, Hybrid retained |
| `14-camera-hybrid-panned.png` | Map panned away (Hybrid) |
| `15-camera-road-after-pan-no-jump.png` | Hybrid → Road, camera unchanged |
| `16-camera-satellite-recentred.png` | Road → Satellite, camera recentred on the moved pin |

The screenshots show Google Maps (including satellite imagery), AMap and
NAVER Maps content; their providers' attribution and terms apply.
