# GCJ-02 Follow-up — Google Places Coordinate Handling in Mainland China

Investigation, 2026-12-01. Documentation only: no source code,
configuration, tests, conversion logic or region boundaries were
changed, no Google API key was used, no paid service was called, and
no Google Directions or navigation testing was performed. Companion to
`docs/gcj02-stage-4b-google-layer-validation-report.md` (not modified).

Design baseline accepted by the owner (not implementation approval):
Google Road = original GCJ-02, Google Satellite = converted WGS-84,
Google Hybrid = original GCJ-02 (road overlays prioritised).

## 1. Executive summary

-   **Google Places results are labelled WGS-84 by default, not by an
    explicit decision for China.** The parser never sets
    `CoordinateSystem`, so every Google result inherits the `MapPlace`
    default `Wgs84`, including mainland-China results.
-   **The label rests on generic Google documentation.** The Places API
    (New) `location` field is a `LatLng`, documented as "Unless specified
    otherwise, this object must conform to the WGS84 standard." No Google
    page read says anything about mainland China, GCJ-02 or offsets.
    For China the datum is therefore **documented generically but not
    established**: the WGS-84 label is an assumption there.
-   **Today the Google Places coordinate is never converted on Google
    Maps.** It goes from the response to the Google marker unchanged
    (section 5). Whatever its datum, it is drawn in Google's own frame.
-   **It is converted exactly once on the AMap map** (Stage 14B
    approximate pin): WGS-84 → GCJ-02. If the Places coordinate is
    already GCJ-02-like, that single code conversion produces an
    effective double offset of about 360 m (pin south-east of the
    place). This is the one live risk found. It is not a code-level
    double conversion.
-   **No other double conversion, metadata loss or non-China risk was
    found.** Coordinates and `CoordinateSystem` are copied together;
    Hong Kong, Macau and Taiwan never reach any conversion.
-   **User-entered coordinates do not exist** in the application today.
-   **The datum cannot be settled from the repository** (no tests, no
    captured responses). Two zero-cost experiments are specified
    (section 9); the decisive one needs owner authorisation because it
    runs the app's normal Google search.
-   **Recommended adjustment:** treat mainland-China Google Places
    results as a third category, "Google-native, datum unverified": show
    them unchanged on Road and Hybrid (correct whichever datum is true,
    because Google draws its own POIs the same way), and do not convert
    them for Satellite until the datum is verified. AMap-sourced GCJ-02
    places follow the accepted baseline in full. No model change is
    needed for this (section 10).
-   **Navigation policy recorded** (section 11): AMap for mainland-China
    navigation; Google Maps in mainland China for display and imagery
    only; Google Directions out of scope.

## 2. Relevant source files and methods

All references verified against the working tree at HEAD `4f83699`.

| File | Lines | Role |
|---|---|---|
| `TravelApp/Services/GooglePlacesDestinationSearchService.cs` | 16–18 | Endpoint `places:searchText`; field mask includes `places.location` |
| same | 143–186 `ParsePlaces` | Parses `places[]` with `System.Text.Json` `JsonDocument` (no typed response model) |
| same | 188–244 `TryParsePlace` | Builds `MapPlace`; sets no `CoordinateSystem`, no `SearchSource`, no `Provider` |
| same | 246–268 `TryParseLocation` | Reads `location.latitude` / `location.longitude` as doubles, range-checks, returns `GeoCoordinate` |
| `TravelApp/Models/MapPlace.cs` | 26–32 | `CoordinateSystem` defaults to `Wgs84` ("the application's canonical representation") |
| same | 48–56 `WithLocation` | Copy with new location and system (used by the conversion service) |
| `TravelApp/Services/RoutedDestinationSearchService.cs` | 91–94 | Sets `SearchSource = Google` on every discovered place; location untouched |
| same | 147–148, 224–229 | Google CN results kept as fallback (AMap search disabled); AMap results limited to `CN` |
| `TravelApp/Services/MapProviderResolver.cs` | 22–43 `ResolveProviderType` | `CN` → AMap, `KR` → NAVER, everything else (including `HK`, `MO`, `TW`) → Google |
| `TravelApp/ViewModels/LiveMapSearchViewModel.cs` | 18–19 | Notice text: "converted from Google's WGS-84 coordinates to GCJ-02" |
| same | 226–231 | Results added unchanged; first result selected |
| same | 288–318 `ApplySelection` | Chooses the display provider |
| same | 326–333 `ResolveMapProvider` | CN or KR result not from that country's own search → Google |
| same | 438–464 `Render`; 485–573 `TryPrepareForProvider` | Prepares a display copy; the only place conversions happen |
| same | 470–476 `GetEstablishedDisplayDatum` | Google → `Wgs84` ("Google Maps Platform documents LatLng as WGS-84") |
| same | 580–591 `PrepareGoogleFallback` | Google fallback copy |
| same | 602–623 `CanSwitchTo` | Allows the AMap map for a Google result only when its country is `CN` |
| same | 644–663 `CopyForProvider` | Copies `Location` and `CoordinateSystem` together; sets display `Provider` |
| `TravelApp/Controls/MapHostView.cs` | 53–77 | Creates the provider control; passes `Location` and the place unchanged |
| `TravelApp/Platforms/Android/Handlers/GoogleMapViewHandler.cs` | 46–87 | Camera and marker at `Location` as given; no map type set |
| `TravelApp/Platforms/Android/Handlers/AMapMapViewHandler.cs` | 184–189 `IsAMapNative` | Marker only for `Provider = AMap` and `CoordinateSystem = Gcj02` |
| `TravelApp/Services/CoordinateConversionService.cs` | 158 `ConvertWgs84ToGcj02` | The single conversion used for the AMap pin (unchanged) |
| `AGENTS.md` | 7.3 rule 9 | "Google results are WGS-84." |
| `docs/map-provider-architecture.md` | 78–79 | Google Places results and Google display: WGS-84, "Google documentation" |

No test project exists (AGENTS.md section 11), so no test documents or
checks the Google datum.

## 3. Google Places result handling

1.  **Request:** `POST places:searchText` with `textQuery`, `pageSize`,
    `languageCode=en`; fields `id, displayName, formattedAddress,
    location, addressComponents, primaryType`.
2.  **Deserialisation:** untyped `JsonDocument`; no response model class.
3.  **Coordinates:** `place.location.latitude` and
    `place.location.longitude` (JSON numbers, decimal degrees), copied
    into `GeoCoordinate(lat, lng)` without transformation. Invalid or
    out-of-range values drop the place.
4.  **Country:** `addressComponents[type=country].shortText`, validated
    as ISO 3166-1 alpha-2.
5.  **Metadata:** no `CoordinateSystem` assignment → default `Wgs84`.
    `SearchSource = Google` is added afterwards by
    `RoutedDestinationSearchService`.

## 4. Current coordinate metadata assignment

| Source | Where set | Value | Basis |
|---|---|---|---|
| Google Places | `MapPlace` default (never set explicitly) | `Wgs84` | Generic `LatLng` documentation; China not addressed |
| NAVER Search Local | `NaverPlaceSearchService.cs:261` | `Wgs84` (explicit) | NCP documentation + verified scale (AGENTS.md 7.3 rule 9) |
| AMap POI search (dormant) | `AMapDestinationSearchService.Android.cs:126` | `Gcj02` (explicit) | AMap-native; unverified for overseas output |
| China test dataset (placeholder) | `ChinaTestLocationDataset.cs:88` | `Gcj02` | Intended; no coordinates populated |
| Home/demo fixtures | `GoogleMapProvider.cs`, `NaverMapProvider.cs` | `Wgs84` default | Singapore and Seoul; not China |
| Conversion output | `CoordinateConversionService` via `WithLocation` | target system | Set by the converter |

Why Google is labelled WGS-84: the model default is WGS-84 as the
application's canonical system, and the code comments and docs cite
Google's generic `LatLng` statement. Nothing in the repository considers
whether that holds inside mainland China.

## 5. Complete coordinate data flow (Google Places result)

| Stage | Code | Coordinate | Metadata |
|---|---|---|---|
| 1. Places response | JSON `location` | as returned by Google | none |
| 2. Parse | `TryParseLocation` → `GeoCoordinate` | **preserved unchanged** | `Wgs84` by default (re-labelled implicitly) |
| 3. Routing | `RoutedDestinationSearchService` 91–94 | unchanged | `SearchSource = Google` added |
| 4. ViewModel | `Results`, `SelectedResult` (226–231) | unchanged; the selected result is never modified | unchanged |
| 5. Provider choice | `ResolveMapProvider` | — | CN Google result → display provider Google |
| 6. Copy | `CopyForProvider` | copied | `Location` and `CoordinateSystem` copied together; `Provider` set to display provider |
| 7a. Google display | `TryPrepareForProvider`: target `Wgs84` = source `Wgs84` → pass-through (554–558) | **unchanged** | `Wgs84` |
| 7b. Google fallback (AMap unavailable) | `PrepareGoogleFallback` → same as 7a | unchanged | `Wgs84`; `Provider` set to the destination provider for display text |
| 8. Google marker | `MapHostView` → `GoogleMapViewHandler.UpdateMarker` | drawn at the raw Google value | — |
| 9. AMap approximate pin (user taps AMap; CN only) | `TryPrepareForProvider` 512–529 → `ConvertWgs84ToGcj02` | **converted once** (WGS-84 → GCJ-02) | `Gcj02`; name "(approximate, converted)"; status notice |
| 10. AMap marker | `AMapMapViewHandler.IsAMapNative` | drawn at the converted value | requires `Provider = AMap` and `Gcj02` (satisfied by step 9) |

Every switch re-prepares from the untouched selected result, so
switching Google ↔ AMap repeatedly never stacks conversions.

## 6. AMap approximate-pin handling

-   Reachable only for a selected result whose country is `CN`
    (`CanSwitchTo` 610–620), when AMap map rendering is enabled and
    supported, and after AMap consent.
-   The conversion is refused for `NearCoverageBoundary` or
    `OutsideCoverage`; the user then sees "Cannot show … on AMap:
    WGS-84 to GCJ-02 conversion …" and the Google fallback.
-   Correctness depends entirely on the Google value being WGS-84:
    -   if it is WGS-84, the AMap pin is approximately right;
    -   if it is GCJ-02-like, the pin is offset by about 360 m
        south-east (the conversion adds the offset a second time in
        effect).
-   The notice text asserts "Google's WGS-84 coordinates", which is the
    unverified assumption.

## 7. Potential double-conversion and metadata risks

| Risk | Finding |
|---|---|
| Code converting the same value twice | **Not found.** One conversion point (`TryPrepareForProvider`), always from the untouched selected result |
| Effective double offset from a wrong datum label | **Possible, live** in the AMap approximate pin (section 6) if Google CN values are GCJ-02-like |
| Wrong representation on Google Maps today | **Unknown, low exposure:** Google CN results are shown unchanged, i.e. in Google's own frame. If Places returns true WGS-84 while Google's road map is GCJ-02-aligned, today's road-layer pin would be about 360 m north-west of Google's own POI. Stage 4B observed Google's web POI for Plaza Central at the GCJ-02 position, which suggests (does not prove) that this is not happening |
| Metadata propagation | `CopyForProvider` and `WithLocation` keep `Location` and `CoordinateSystem` paired. **OK** |
| Google results passed to AMap without handling | No: AMap handler draws only `Gcj02` places, and the Google value reaches it only through the conversion. **OK**, apart from the datum assumption |
| AMap-sourced GCJ-02 on Google (dormant path) | Converted GCJ-02 → WGS-84 (`TryPrepareForProvider` 560–569). Under the accepted baseline this is wrong for the Road layer (about 360 m off Google's own building). Not reachable while AMap search is disabled |
| User-entered coordinates | No such feature or code path exists |
| Non-China locations | Google target `Wgs84` = source `Wgs84`: never converted. NAVER results never converted. **No risk found** |
| Hong Kong, Macau, Taiwan | Country `HK`, `MO`, `TW` → Google; `CanSwitchTo` denies AMap; no conversion. The coverage region also excludes them, so even a mislabelled `CN` near these areas is refused rather than converted. **OK** |
| Country/geography mismatch | A `CN`-coded result in a near-boundary area (Shenzhen/Hong Kong, Zhuhai/Macau) is refused for AMap; the known Ruili/Heihe/Mohe boundary defect makes some mainland results "outside", also refused. Fail-safe, not wrong |

## 8. Confirmed facts versus assumptions

Confirmed (source code or primary documentation):

1.  Google coordinates are copied from the response without
    transformation and labelled `Wgs84` by default.
2.  They are never converted on Google Maps and converted exactly once
    for the AMap approximate pin.
3.  `CoordinateSystem` travels with `Location` through every copy.
4.  Google's `LatLng` type is documented as WGS-84 "unless specified
    otherwise" (Places API reference and `google/type/latlng.proto`).
5.  The Places API reference, Places policies and Maps coverage pages
    say nothing about mainland China, GCJ-02 or offsets. The coverage
    page lists China for map tiles and geocoding, and has no Places
    column.
6.  Stage 4B (visual, ±50 m): Google's road layer aligns with GCJ-02;
    its imagery aligns with TripTrace WGS-84; Google's web POI for Plaza
    Central sits at the GCJ-02 position.

Assumptions (not established):

1.  That Places API `location` values in mainland China are WGS-84
    (current code). Generic documentation only.
2.  That they are GCJ-02-like (suggested by Stage 4B). Observed on
    Google Maps web, not in an API response, at one POI.
3.  That the Google Maps Android and iOS SDK road layers behave like
    Google Maps web (Stage 4B tested the web only).
4.  That AMap's map expects GCJ-02 for the converted pin (AGENTS.md
    section 7.3 rule 9 already marks AMap's datum as unverified).

## 9. Outstanding datum-verification requirements

The question to answer: for a mainland-China place, is the Places API
`location` near the TripTrace WGS-84 position or near the GCJ-02
position? The two candidates are about 360 m apart in Chengdu, so a
visual or ±20 m comparison is decisive; survey accuracy is not needed.

**Experiment G1 — Google Maps web POI coordinate (zero cost, no key,
browser only; can be done without further approval).** For the Stage 4B
POIs (Plaza Central; East Railway Station; Panda Base; Gold Top) and two
controls (one Hong Kong POI, one Singapore POI): open the POI's own
Google Maps page and read its coordinate from the page URL (the
`!3d<lat>!4d<lon>` values) or the "What's here" read-out. Compare with
the AMap GCJ-02 value and the TripTrace WGS-84 value. Expected
discriminator: within about 30 m of one and about 330–390 m from the
other. Controls should show no ~360 m behaviour. Limitation: this
establishes Google's map-database position, not what the API returns.

**Experiment G2 — the app's own Places result (decisive; needs owner
authorisation because it performs the app's normal Google Places search
with the existing key; within Google's free usage but not "no key").**
On the founder Android device, with no code change:

1.  Search "Chengdu Plaza Central" (and one other test POI) in Live Map
    Search. The result is shown on Google Maps (road layer).
2.  Record whether the pin sits on Google's own Plaza Central building
    and label (expected if the API value is GCJ-02-like) or about 360 m
    north-west of it (expected if true WGS-84).
3.  Tap AMap (consent already given). Record whether the "approximate,
    converted" pin sits on AMap's own Plaza Central label, or about
    360 m south-east of it.
4.  Screenshot both. Optional and stronger: compare against AMap's own
    POI marker for the same place on the AMap website.

Interpretation: G2-2 on the building and G2-3 offset about 360 m
south-east → the API value is GCJ-02-like and the Stage 14B pin is
wrong. G2-2 offset north-west and G2-3 on the label → the API value is
WGS-84 and current labels are right. Mixed results → inconclusive;
repeat at another POI.

Not acceptable: calling the Places API directly with the key, any paid
SKU, Google Directions, or any third-party conversion service.

## 10. Recommended architecture adjustments

The Stage 4B adapter (report sections 11–12) assumed every place has a
known datum. The smallest adjustment is to make the Google placement
decision depend on the coordinate's **origin category**, which the
existing model already expresses through `SearchSource`,
`CoordinateSystem` and `CountryCode`.

### 10.1 Categories and Google layer behaviour

Mainland-China rules apply only when **both** gates pass: `CountryCode`
is `CN` (provider policy; excludes HK, MO, TW) **and** the conversion
service classifies the position as `Covered` (geography; excludes the HK,
Macau, Taiwan rectangles and the near-boundary band).

| Category | Identified by | Road | Hybrid | Satellite |
|---|---|---|---|---|
| A. AMap-native GCJ-02 (AMap POI search, dormant; test dataset) | `CoordinateSystem = Gcj02`, both gates pass | original | original | TripTrace WGS-84 (one conversion) |
| B. TripTrace-converted WGS-84 | produced inside the adapter only | — | — | used for A's Satellite position; never stored back, never reconverted |
| C. Google Places, mainland China | `SearchSource = Google`, both gates pass | original (unchanged) | original | **original, labelled "approximate on satellite"; no conversion until G1/G2 settle the datum** |
| D. Google Places elsewhere (including HK, MO, TW) | any other case | original | original | original |
| E. NAVER and other WGS-84 providers | `SearchSource = Naver` etc. | original | original | original (never converted) |
| F. User-entered coordinates | (no feature exists) | — | — | Future: must declare its datum explicitly; default is category D behaviour |
| G. Gate failures (A or C with `NearCoverageBoundary`, `OutsideCoverage`, `NotConverged`) | conversion status | original | original | no pin on Satellite, with a notice (category A); original (category C) |

Why category C is safe before verification: on Road and Hybrid, a
Google Places coordinate is drawn in the same frame as Google's own POI
labels, so showing it unchanged is consistent with Google's own map
whichever datum is true. Only Satellite depends on the datum, so only
Satellite waits.

### 10.2 After verification

-   If G2 shows GCJ-02-like: category C becomes "Google CN = GCJ-02":
    Satellite gets the TripTrace WGS-84 position (like category A). The
    AMap approximate pin must then **skip** the WGS-84 → GCJ-02
    conversion and its notice text must change. This touches the Google
    and AMap display paths (`TryPrepareForProvider` 512–529, notice
    18–19) and documentation (AGENTS.md 7.3 rule 9,
    `map-provider-architecture.md` section 3), so it needs separate
    approval.
-   If G2 shows true WGS-84: category C Satellite stays original; Road
    and Hybrid would need WGS-84 → GCJ-02 (one conversion). Current
    labels and the AMap pin are correct.

### 10.3 Model and component changes

-   **No change to `MapPlace`, `CoordinateSystem` or the conversion
    service.** A new enum value (for example "unverified") is not
    recommended: `TryPrepareForProvider` and `IsAMapNative` switch on
    `CoordinateSystem`, so a new value would silently change the AMap
    and NAVER paths.
-   The Stage 4B components stand, with one addition: the proposed
    `GoogleMapPlacementService` takes its category-C behaviour from a
    single named policy constant (for example
    `GooglePlacesChinaDatum = Unverified | Gcj02Like | Wgs84`), set to
    `Unverified` until G2 is reviewed. Changing it is then a one-line,
    reviewable decision.
-   `GoogleMapPlacement` gains a `SatelliteBasis` field
    (`Converted`, `Unchanged`, `Unavailable`) so the UI can show the
    right notice.
-   The dormant GCJ-02 → WGS-84 Google branch (`TryPrepareForProvider`
    560–569) is replaced by the placement service for Google only, as
    already proposed; AMap and NAVER branches stay untouched.

### 10.4 Requirement check

| # | Requirement | How |
|---|---|---|
| 1–2 | Preserve values and metadata | Selected result never modified; placement holds positions separately |
| 3 | No double conversion | At most one conversion per placement; category C not converted until verified |
| 4 | Conversion independent of display | Only the placement service calls the converter; handlers select |
| 5 | Policy only where appropriate | Two gates (country `CN` + `Covered`) |
| 6 | AMap and NAVER unchanged | No change to their branches, controls or handlers in the adapter work |
| 7 | WGS-84 elsewhere | Categories D and E unchanged on every layer |
| 8 | HK and Macau excluded | Country gate and coverage gate both exclude them |
| 9 | Runtime layer switching | Positions precomputed; switching only reselects |
| 10 | No unverified Google datum assumed | Category C uses only the datum-independent behaviour until verified |

## 11. Navigation-provider policy (owner decision, recorded)

-   Mainland China: **AMap is the designated provider for actual
    navigation, directions, routing and local map services.** (AMap's
    routing and navigation remain disabled under the map-rendering-only
    restriction, AGENTS.md section 7.4, until the owner authorises
    them.)
-   Google Maps in mainland China: optional map display, location
    visualisation and satellite imagery only.
-   Google Directions, routing and navigation are **outside the scope**
    of this work. The Directions observations in the Stage 4B report
    (section 9) are historical and must not inform implementation.
-   Hong Kong and Macau: existing provider selection preserved (Google,
    via `MapProviderResolver`); mainland-China GCJ-02 rules are not
    applied.
-   No provider-selection code was changed.

## 12. Implementation risks

1.  Shipping category C with conversion before G2 could move every
    Google China pin by about 360 m the wrong way.
2.  The live Stage 14B AMap pin may already be about 360 m off (section
    6); unchanged until G2 and an approved fix.
3.  The SDK road layers (Android, iOS) are assumed to match Google Maps
    web; Stage 4B tested the web only.
4.  Country-code and coverage gates can disagree near borders; the
    design fails safe (no conversion, notice), which may surprise users
    in Shenzhen or Zhuhai.
5.  Notice wording ("approximate on satellite") needs owner approval.
6.  No test project; regression relies on a scratch harness and device
    checks.
7.  iOS has never been built.

## 13. Regression test recommendations

Scratch harness (outside the repository, as in Stage 4A), for the pure
placement logic:

-   Category A: the eight GCJ-02 locations → Road/Hybrid exactly
    original; Satellite exactly the TripTrace outputs in register
    section 8.
-   Category C: a CN Google place → identical position on all layers
    while the policy is `Unverified`.
-   Categories D and E: Hong Kong, Macau, Taipei, Singapore, Paris,
    Seoul NAVER → identical on all layers; no converter call.
-   Gate cases: Zhuhai Gongbei, Shenzhen Futian near the boundary,
    Ruili, Heihe, Mohe → no conversion, notice.
-   Repeated layer switching → no position drift.

Device checks (Android, Release-signed only when authorised):

-   CN Google result on Road, Satellite, Hybrid, and switched to AMap
    (Stage 14B behaviour unchanged until a decision).
-   KR result on NAVER and on the Google fallback (unchanged).
-   HK and Macau results: Google only, no AMap option, no conversion.
-   A non-China result on all layers (unchanged).
-   No Google Directions tests (out of scope).

## 14. Final recommendation

1.  Do **not** treat Google Places mainland-China coordinates as either
    WGS-84 or GCJ-02 in new code until verified. The current WGS-84
    label is a generic-documentation assumption.
2.  Run G1 (free, no key) now if approved, and G2 (normal app search on
    the founder device) as the decisive check. G2 also tells whether the
    live AMap approximate pin is about 360 m off.
3.  The adapter can be implemented safely **now** for categories A, D,
    E and G, and for category C on Road and Hybrid; category C Satellite
    waits for G2. No model, conversion or boundary change is needed.
4.  Keep AMap as the mainland-China navigation provider and Google
    Directions out of scope; keep Hong Kong and Macau on existing
    behaviour.
