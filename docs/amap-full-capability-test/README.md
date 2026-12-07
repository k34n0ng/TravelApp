# AMap Full-Capability Test (Group A) — 2026-12-07

Temporary, owner-authorised test on branch `test/amap-full-capability`
(from `main` `9d057fb`; never merged). Baseline and revert steps:
`docs/live-map-search-baseline-2026-12-07.md`.

## Scope

Group A only: the AMap search SDK in the existing binding
(`com.amap.api:3dmap-location-search` `11.2.100_loc11.2.100_sea9.8.1`),
called with the AMap Android SDK key (`com.amap.api.v2.apikey`). AMap
location (Group B) and AMap Web Services (Group C) were not enabled.

Changes on the branch: `AMapCapabilities.PoiSearchEnabled = true` and
`FullCapabilityTestEnabled = true`; temporary AMap Feature Tests page
(`AMapFeatureTestService`, `AMapFeatureTestViewModel`,
`AMapFeatureTestPage`, `Models/AMapFeatureTestResult`) opened from an
"AMap tests" button on Live Map Search; logcat output (tag
`MerbyteAMapTest`) for test results and Live Map Search AMap POI errors.
The Google Places fallback is unchanged.

## Build and device

- Signed Release APK, `-p:MerbyteNaverApiHubPrototype=true` (`MERBYTENAVER002`
  shown; NAVER and AMap manifest values present). SHA-256
  `B317776B91CEC0344FBEEE780E041F79DDB3530BA20A4932740E8C7EA075A123`.
- `scripts\Verify-AndroidApkSigning.ps1 -Configuration Release`: PASS
  (Merbyte SHA-1 `CE:04:DE:56:C0:91:61:4A:5F:C5:1D:83:03:D4:35:76:80:62:41:AD`,
  not debuggable, package `com.merbyte.travelapp`).
- Device: LG V40 (LM-V405), Android 10, arm64-v8a. Installed with
  `adb install -r`. AMap privacy consent accepted in the app.

## Results (AMap Feature Tests page, 21:44–21:45 device time)

| # | Feature | Outcome | AMap code |
|---:|---|---|---|
| 1 | POI keyword search (English) | Refused | 1012 |
| 2 | POI keyword search (Chinese, city 成都) | Refused | 1012 |
| 3 | POI detail by ID | Not run (no POI ID from test 2) | — |
| 4 | Geocoding | Refused | 1012 |
| 5 | Reverse geocoding | Refused | 1012 |
| 6 | Input tips | Refused | 1012 |
| 7 | Driving route | Refused | 1012 |
| 8 | Walking route | Refused | 1012 |
| 9 | Cycling route | Refused | 1012 |
| 10 | Public transit route | Refused | 1012 |
| 11 | District search | Refused | 1012 |
| 12 | Weather (live) | Refused (listener callback code) | 1012 |
| 13 | POI search vs the 8 test locations | Refused (all 8) | 1012 |

AMap error 1012 is `INSUFFICIENT_PRIVILEGES`, "权限不足，服务请求被拒绝"
(insufficient privileges: service request refused). Every call reached
AMap's servers (about 0.9–1.3 s each) and was refused there.

Live Map Search (21:52–21:56): three AMap POI searches (English, Chinese,
English) were each refused with 1012; the Google Places fallback was shown.

Not observed: no Android runtime permission was requested or denied (Group A
needs none); no crash (`AndroidRuntime` / native `DEBUG` logs empty); no key
or signature error (1001, 1002, 1008, 1009) and no quota error (1004, 1005,
1010).

## Interpretation

- The AMap key and the app identity (package name and Merbyte release
  certificate) are accepted: AMap answered with a privilege error, not a key
  or signature error, and AMap map rendering already works with the same key.
- The key or account is not entitled to any AMap search service (POI,
  geocoding, input tips, routes, district, weather) from this SDK. This is an
  account or entitlement decision on AMap's side, not an app defect; it
  matches the open question to AMap sales (project tracker, item 4).
- The app's fallback works as designed under a real AMap refusal.

## Not tested

AMap location (Group B), AMap Web Services REST APIs with the Web Services
key (Group C), and iOS.
