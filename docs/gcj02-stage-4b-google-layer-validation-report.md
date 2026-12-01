# GCJ-02 Stage 4B — Google Maps China Layer-Specific Coordinate Validation

Stage 4B, 2026-12-01. Documentation only. No source code, configuration,
conversion logic or region boundary was changed, and nothing was
committed. Companion to `docs/gcj02-eight-location-validation-register.md`
and `docs/gcj02-independent-reference-source-assessment.md` (neither was
modified).

## 1. Executive summary

-   **Browser update (Stage 4B browser run, 2026-12-01).** Claude in
    Chrome became available after the first pass, and the blocked tests
    were run: road and satellite/hybrid with both representations at all
    four locations, plus Google Directions for 002. Results are in
    sections 5–9, screenshots in `docs/gcj02-stage-4b-screenshots/`.
    At **all four locations** the original GCJ-02 pin sits on Google's
    road-layer features and the TripTrace WGS-84 pin sits on the
    corresponding imagery feature; the two pins are roughly 350 m apart,
    as computed. Google Directions resolved the GCJ-02 coordinate to
    Plaza Central itself and the WGS-84 coordinate to a different shop
    about 360 m north-west. All distances below are visual estimates
    from the 100 m scale bar.
-   (First pass, superseded by the update above: no browser tool was
    available, so the visual tests were stopped rather than simulated.)
-   **The conversion part of Steps 1 and 2 is done.** The existing
    `CoordinateConversionService.ConvertGcj02ToWgs84` (unmodified,
    default options) was run on all eight locations; the four Stage 4B
    locations are listed in section 4.
-   **The earlier Plaza Central observation is numerically consistent
    with the hypothesis.** The visually estimated offset between
    Google's road overlay and its imagery (about 300–375 m, overlay to
    the south-east) matches the computed GCJ-02 → WGS-84 shift at that
    point (360.6 m; the GCJ-02 position lies south-east of the WGS-84
    position, bearing about 138°). This is a calculation compared with a
    single visual estimate, not a measurement.
-   **Policy: supported, moderate confidence.** After the browser run,
    road = GCJ-02 and satellite = WGS-84 is consistent at 4 of 4
    locations (strong evidence at 002, 006 and 007; weaker at 001 where
    the gate is unlabelled). Hybrid: prioritise the road overlay
    (GCJ-02). Not implemented (section 10).
-   **A design and implementation proposal is provided** (sections 11
    and 12) for owner approval. It is not implemented.
-   **New risk identified from the source code** (section 14, item 1):
    the app tags every Google Places result as WGS-84. If Google Places
    returns road-layer-aligned (GCJ-02-like) coordinates in mainland
    China, the existing Stage 14B path that converts Google results
    WGS-84 → GCJ-02 for the AMap map would shift the AMap pin by about
    360 m. This is unverified and needs a test before the adapter is
    built. The browser run raises its likelihood: Google's own POI for
    Plaza Central ("Plaza Central Office Tower Bldg. 2") is placed at the
    GCJ-02 position (section 9).
-   **Step 6** (independent geographical accuracy plan) is complete as a
    plan (section 13).

| Step | Status |
|---|---|
| 1. Plaza Central controlled test | **Done** (browser run): A–E, with labels-off imagery |
| 2. Three additional locations | **Done** (browser run); 001 identification only probable |
| 3. Coordinate-selection policy | Done; **supported at 4/4, moderate confidence**; not implemented |
| 4. Display adapter design | Done (proposal) |
| 5. Implementation proposal | Done (proposal; nothing implemented) |
| 6. Independent accuracy validation plan | Done (plan; no data collected, no status changed) |
| Supplementary: Google Directions | **Done for 002** (driving and walking, both representations) |

## 2. Baseline Git state

Recorded before any change:

-   Branch `main`, HEAD `4f83699824d4fadf16ef131abe21c97d990e118e`.
-   `git status --short`:

    ```
    ?? docs/gcj02-eight-location-validation-register.md
    ?? docs/gcj02-independent-reference-source-assessment.md
    ```

-   No tracked changes, nothing staged.
-   SHA-256 of the two existing untracked documents (used to confirm
    they were preserved):
    -   register: `64F727589CB948808F9C3D0C9563670CA7CAA134A78A09377DBD113123CA6C3C`
    -   assessment: `1BE4F4297F09FCE223E35C055B2F06BD3BD16FFF9308EF18F33B68CC325CAA33`
-   `AGENTS.md`, `docs/map-provider-architecture.md` (section 3) and
    `docs/project-tracker.md` were read; none was modified.

## 3. Test methodology

### 3.1 Planned (from the stage brief)

For each location: Google road layer and Google satellite layer, each
with the original GCJ-02 coordinate and the TripTrace WGS-84 coordinate
(tests A–D), plus hybrid mode (test E); same centre and zoom throughout;
pin compared with the identified physical building; displacement and
direction estimated only from visible scale; visual estimates labelled
as such; screenshots captured.

### 3.2 What was possible in the first pass (superseded by 3.2a)

-   A tool search for browser control returned no Claude in Chrome tools
    and no built-in browser tools. The stage brief says to stop the
    affected task in that case, so tests A–E, the three-location repeat
    and the Directions test were not attempted. No web page was opened
    and no Google or AMap service was queried.
-   Conversions were run offline with a scratch console project outside
    the repository that compiles the repository's conversion files by
    link (read-only) and runs them through the signed `dotnet` host
    (Smart App Control blocks unsigned executables on this machine).
-   Shift distances and bearings were computed with the haversine formula
    (mean Earth radius 6,371,008.8 m) and the initial great-circle
    bearing.

### 3.2a Browser run (performed)

Claude in Chrome, visible interface only (no page scripting, no APIs,
no sign-in actions, no cost), Google Maps web, 2026-12-01:

1.  Each coordinate entered through the documented URL form
    `https://www.google.com/maps/place/<lat>,<lon>/@<centre>,17z`
    (road) or `.../@<centre>,935m/data=!3m1!1e3` (satellite). Google's
    read-back of every coordinate in degrees-minutes-seconds was checked
    against the input (for example 002 GCJ-02 → 30°39'22.0"N
    104°04'18.8"E; 002 WGS-84 → 30°39'30.7"N 104°04'09.8"E).
2.  **Same viewport for all four combinations at a location:** the
    centre is fixed at the midpoint of the two representations, zoom 17
    (935 m view), scale bar 100 m ≈ 82 px. Because the viewport is
    identical, a pin's screen position is the same on every layer.
3.  Satellite with labels off hides the pin (confirmed at 002). Pins
    were therefore compared on Satellite with labels on (hybrid), and
    for 002 and 001 a labels-off screenshot of the identical viewport
    was taken to read the imagery under the known pin screen positions.
    For 006 and 007 the imagery was read through the hybrid view.
4.  Displacements were estimated from pixel distance and the scale bar:
    **visual estimates, ±50 m at best**, not measurements.
5.  Screenshots were cropped to remove the browser's account and
    history panel and the account avatar; one device name was masked in
    the Directions screenshots. No other edits.

### 3.3 Suggested procedure when a browser tool is available

1.  Open Google Maps at `https://www.google.com/maps/search/?api=1&query=<lat>,<lon>`
    (documented Maps URL, no API key, no cost) for each coordinate; read
    back the coordinate Google displays to confirm the entry.
2.  Use the same zoom (for example 18) for every comparison; record the
    scale bar length.
3.  For satellite tests, switch to Satellite with labels off. If the pin
    disappears, keep the URL's centre (the searched coordinate is the map
    centre) and use the centre cross or a right-click "What's here?"
    read-out as the reference.
4.  For hybrid, satellite with labels on: compare road centrelines and
    building labels with the imagery, independently of the pin.
5.  Screenshot each state; store under
    `docs/gcj02-stage-4b-screenshots/` (to be created only then).

## 4. Coordinate conversion outputs

Produced by the unmodified repository service, default options (0.1 m
tolerance, at most 20 iterations). All eight converted with status
`Success` in 2 iterations; output identical to the earlier run recorded
in register section 8.

| ID | Location | Original GCJ-02 (lat, lon) | TripTrace WGS-84 (lat, lon) | Residual (m) | Shift (m) | Bearing GCJ-02 → WGS-84 | N / E component (m) |
|---|---|---|---|---|---|---|---|
| 001 | Giant Panda Base South Gate | 30.7322, 104.1456 | 30.734600785719042, 104.14308871141495 | 0.00072 | 359.0 | 318.0° | +267.0 / −240.0 |
| 002 | Chengdu Plaza Central | 30.6561, 104.0719 | 30.65851625453828, 104.06938606397405 | 0.00094 | 360.6 | 318.2° | +268.7 / −240.5 |
| 006 | Chengdu East Railway Station | 30.6286, 104.1408 | 30.63104079097224, 104.13828632472415 | 0.00063 | 362.6 | 318.5° | +271.4 / −240.5 |
| 007 | Emei Mountain Gold Top | 29.5201, 103.3374 | 29.52276043410792, 103.3352436225273 | 0.00210 | 362.0 | 324.8° | +295.8 / −208.7 |

The remaining four (003, 004, 005, 008) are in register section 8 and
were reproduced unchanged. `ResidualMetres` measures numerical
convergence only, not accuracy. The "shift" is the size of the
conversion, not an error.

Consequence for the layer test: at all four locations the two
representations are about 360 m apart, so if one layer is GCJ-02-aligned
and the other WGS-84-aligned, the wrong representation should be visibly
displaced by roughly 360 m, the GCJ-02 point lying south-east of the
WGS-84 point (Chengdu bearing about 138°, Emei about 145°). At zoom 18
this is several screen widths on a phone and is unambiguous.

## 5. Chengdu Plaza Central (Step 1)

### 5.1 Preliminary evidence carried over (not re-observed)

The earlier Claude Chrome experiment, as reported in the stage brief, not
re-inspected here and with no screenshot available to this session:

-   AMap standard map and AMap satellite: AMap's POI marker on the Plaza
    Central building. (AMap's exact numerical POI coordinate was not
    retrieved; the AMap POI detail page URL is not recorded here.)
-   Google road layer at 30.6561, 104.0719: pin inside Google's Plaza
    Central building outline.
-   Google satellite, labels off: photograph displaced relative to the
    pin.
-   Google hybrid: pin consistent with the vector road overlay; overlay
    displaced relative to the photograph, by an estimated 300–375 m,
    overlay to the south-east of the imagery features. Visual estimate.

### 5.2 Results of this stage

Browser run (viewport centre 30.6573, 104.0706, zoom 17):

| Test | Layer | Coordinate | Observation (visual) | Screenshot |
|---|---|---|---|---|
| A | Road | GCJ-02 30.6561, 104.0719 | Pin inside Google's 中环广场 / Plaza Central block (Shuncheng Ave, Dongyu St, Jiaotong Rd). **Aligned** | `002-A-road-gcj02.jpg` |
| B | Road | WGS-84 30.65851625453828, 104.06938606397405 | Pin on Shudu Blvd Renmin E Rd west of Binlong St, outside the block; ≈ 350 m NW of Plaza Central. **Displaced** | `002-B-road-wgs84.jpg` |
| C | Satellite | GCJ-02 | Pin over a different city block; the probable Plaza Central complex in the imagery is ≈ 340 m NW of the pin. **Displaced** | `002-C-hybrid-gcj02.jpg`, `002-satellite-labels-off.jpg` |
| D | Satellite | WGS-84 | Pin on the probable Plaza Central complex in the imagery (tower with round podium on the curved corner beside the wide north–south road), within ≈ 40 m. **Aligned (probable identification)** | `002-D-hybrid-wgs84.jpg`, `002-satellite-labels-off.jpg` |
| E | Hybrid | overlay vs imagery | Overlay clearly offset: overlay Shuncheng Ave is drawn ≈ 200 px (≈ 245 m) east of the wide north–south road in the imagery, and overlay roads cross building roofs. Offset direction overlay → imagery is north-west | `002-C-hybrid-gcj02.jpg` |

### 5.3 Analysis

The computed GCJ-02 → WGS-84 vector at 002 is 360.6 m towards 318.2°
(north-west; east component −240.5 m). The observed pin separation
(≈ 350 m NW) and the overlay–imagery east–west offset (≈ 245 m) agree
with that calculation within visual-estimate precision. The four tests
confirm the earlier preliminary observation and add the two missing
tests (B and D). Limitation: the Plaza Central building in the imagery
is identified from block shape and road geometry only (no label in
labels-off imagery), so test D is a probable, not certain,
identification.

## 6. Three additional locations (Step 2)

Browser run; same method as 002 (midpoint centre, zoom 17). All
distances are visual estimates. Screenshots `<id>-A-road-gcj02.jpg`,
`<id>-B-road-wgs84.jpg`, `<id>-C-hybrid-gcj02.jpg`,
`<id>-D-hybrid-wgs84.jpg` (and `001-satellite-labels-off.jpg`).

| ID | Road + GCJ-02 | Road + WGS-84 | Satellite + GCJ-02 | Satellite + WGS-84 | Hybrid | Verdict |
|---|---|---|---|---|---|---|
| 001 Panda Base South Gate | Pin at the base's southern edge where Google's Xiongmao Blvd meets the base, by Huilong Ecology Parking | Pin inside the base's internal path network ≈ 350 m NW, not at an entrance | Pin over open green ground SE of the visitor complex; no feature | Pin at the end of the imagery boulevard on the west side of the large entrance plaza and visitor complex | Overlay Xiongmao Blvd arc drawn ≈ 300–350 m SE of the matching imagery road | Consistent with policy; **identification only probable** (Google labels no "South Gate"; entrance inferred from the imagery plaza and road layout) |
| 006 East Railway Station | Google's road map draws no station footprint; pin in the railway corridor beside the station-area POIs (Station No. 9 entrance, East Square) | Pin on Yalongjiang Rd west of the railway corridor, ≈ 350 m NW | Pin on a separate long roof south-east of the main station hall | Pin on the main station hall roof | Overlay roads cross the station roof and platforms; clearly offset | Satellite result **clear**; road result **consistent but weaker** (no footprint) |
| 007 Emei Gold Top | Pin on the west end of the summit walkway network, ≈ 100 m W of Google's 十方普贤 (Shifang Puxian, Golden Buddha) POI | Pin off the walkway network in blank terrain | Pin in forest south-east of the summit complex; no feature | Pin on the summit temple complex, ≈ 90 m W of the golden statue | Overlay walkways drawn over forest SE of the imaged summit complex | Consistent with policy; **both representations are ≈ 90–100 m from the statue**, so the AMap point is not the statue (see note) |

Notes:

-   007: the relative result is clear (each representation lands on its
    own layer's summit features), but the supplied point itself lies
    about 90–100 m west of the Golden Buddha on both layers. This is a
    source-point definition question for Measurement A, not a layer
    effect. Imagery at the summit has strong terrain-related striping.
-   No location was substituted.

Notes from the planning pass (kept):

-   001: the reference point is the South Gate itself, not the base as a
    whole; the gate plaza and car park are visible features.
-   006: a very large station building; use a defined point (for example
    the main west entrance) or the pin will look "aligned" anywhere on
    the roof. A 360 m shift is still about half the building's length.
-   007: a mountain summit with the Golden Buddha statue and temple
    complex; imagery may be oblique, cloudy or low-resolution, and terrain
    relief can displace imagery. Mark inconclusive if the statue cannot be
    identified.

## 7. Screenshots and evidence references

Browser run: 21 JPEG screenshots (about 4.2 MB) in
`docs/gcj02-stage-4b-screenshots/`, captured in this session by Claude
in Chrome and inspected before being cited:

| Location | Files |
|---|---|
| 002 | `002-A-road-gcj02`, `002-B-road-wgs84`, `002-C-hybrid-gcj02`, `002-D-hybrid-wgs84`, `002-satellite-labels-off` |
| 001 | `001-A-road-gcj02`, `001-B-road-wgs84`, `001-C-hybrid-gcj02`, `001-D-hybrid-wgs84`, `001-satellite-labels-off` |
| 006 | `006-A-road-gcj02`, `006-B-road-wgs84`, `006-C-hybrid-gcj02`, `006-D-hybrid-wgs84` |
| 007 | `007-A-road-gcj02`, `007-B-road-wgs84`, `007-C-hybrid-gcj02`, `007-D-hybrid-wgs84` |
| Directions | `dir-002-gcj02-driving`, `dir-002-wgs84-driving`, `dir-002-wgs84-walking` |

`001-satellite-labels-off.jpg` also shows an accidental "dropped pin"
card (30.734779, 104.142068) from a click on the map; it is not
evidence. The screenshots contain Google map data and imagery (©
Google, Airbus, Maxar, CNES as credited on each image); they are
internal evidence, and whether they may be committed or published
should be decided by the owner. The preliminary Plaza Central evidence
in section 5.1 remains quoted from the stage brief.

## 8. Road / satellite / hybrid comparison

| Layer | Hypothesis | Evidence available | Assessment |
|---|---|---|---|
| Road | GCJ-02 aligns | Browser run: GCJ-02 aligned and WGS-84 displaced ≈ 350 m NW at 4/4 | **Supported.** Strong at 002 (building outline) and 007 (walkway network); weaker at 001 and 006 (no labelled gate, no station footprint) |
| Satellite | WGS-84 aligns | Browser run: WGS-84 on the imaged feature and GCJ-02 displaced ≈ 350 m SE at 4/4 | **Supported.** Strong at 006 and 007; probable identification at 002 and 001 |
| Hybrid | Overlay and imagery misaligned | Browser run: visible overlay–imagery offset at 4/4, direction overlay → imagery NW | **Confirmed** at all four (magnitude visual, consistent with ≈ 360 m) |

Generally reported (not verified in this stage): Google's mainland-China
road map uses licensed Chinese map data in GCJ-02 while its imagery is
WGS-84, producing the well-known offset. This is background knowledge,
not evidence for TripTrace's purposes.

## 9. Google Directions findings (supplementary)

Browser run for 002, origin "Tianfu Square, Chengdu" (a public place
name), documented Directions URL
`https://www.google.com/maps/dir/?api=1&origin=...&destination=<lat>,<lon>&travelmode=...`:

| Destination | Google's resolved destination | Driving | Walking | Endpoint |
|---|---|---|---|---|
| GCJ-02 30.6561, 104.0719 | "Plaza Central Office Tower Bldg. 2" (the intended place) | 2.0 km, 10 min, via Shudu Blvd | 17 min (mode tab) | At the Plaza Central block on the road layer; sensible |
| WGS-84 30.65851625453828, 104.06938606397405 | "STYLE WOMAN POEMA COSTUME", a shop on Shudu Blvd Renmin E Rd | 700 m, 5 min | 450 m, 8 min | On Shudu Blvd ≈ 360 m NW of Plaza Central; sensible for the coordinate, wrong for the intended place |

Findings:

-   Both representations produced driving and walking routes; routing
    itself worked for both. Driving and walking ended at the same
    resolved destination for each coordinate.
-   Google resolved the **GCJ-02** coordinate to the intended place and
    the **WGS-84** coordinate to an unrelated shop ≈ 360 m away. For
    navigation to a mainland-China place in Google Maps, the GCJ-02
    representation is the one that reaches the intended destination at
    this location.
-   Google's own POI for Plaza Central sits at the GCJ-02 position,
    which raises the likelihood of question 14.1 (Google Places
    coordinates in China being GCJ-02-like). Not verified through the
    Places API.
-   One location only; other locations were not tested to keep the
    supplementary task small.

## 10. Coordinate-selection policy (Step 3)

### 10.1 Candidate policy

| Google layer | Candidate pin representation | Reason |
|---|---|---|
| Road (normal) | Original GCJ-02 | Pin should sit on Google's own buildings, roads and labels |
| Satellite (labels off) | Converted WGS-84 | Pin should sit on the photographed feature |
| Hybrid | **Original GCJ-02 (recommended priority: road overlay and labels)** | See 10.2 |
| Terrain | Treat as road (untested) | Terrain draws the road overlay |

Applies only to places whose GCJ-02 position is inside the coverage
region (`Covered`). Outside coverage, near the boundary, or for any
non-China place, the pin is the place's own coordinate on every layer
(no change from today).

**Status after the browser run: supported by consistent evidence at all
four locations. Confidence: moderate.** Raised from low because every
combination was observed with screenshots and the directions of
displacement match the computed shift everywhere. Not high because:
four locations, all in Sichuan; visual estimates only; 001 and 002
imagery identifications are probable rather than certain; 006 has no
road-layer footprint. The policy is not implemented; implementation
still needs owner approval and question 14.1 resolved.

(First-pass status, superseded: not established, low confidence.)

### 10.2 Hybrid conflict

In hybrid, the pin cannot match both the photograph and the overlay; they
disagree by about 360 m. Recommendation: **align with the road overlay
and labels (GCJ-02)**, because:

-   TripTrace users find a place by its name, street and neighbouring
    labels, all of which are drawn by the overlay; a pin 360 m from its
    own label is more confusing than a pin offset from the photograph.
-   Google's own place labels, and (to be tested) Directions endpoints,
    are expected to follow the road data.
-   The imagery offset is visible to the user in hybrid anyway (roads
    drawn beside, not on, the photographed roads), so the mismatch is
    explained by the map itself.
-   Browser evidence: Google Directions resolved the GCJ-02 coordinate
    to the intended place and the WGS-84 coordinate to a different shop
    (section 9), and in hybrid the road overlay was offset at all four
    locations.

Mitigation: show a short notice in hybrid and satellite modes in mainland
China that Google's imagery and road data are offset there and the pin is
approximate.

### 10.3 What would change the recommendation

-   Any location where the road layer aligns with WGS-84 rather than
    GCJ-02 (for example areas where Google's road data differs).
-   Inconsistent offsets between locations (for example Emei's terrain).
-   Directions resolving the GCJ-02 coordinate to a wrong place.

## 11. Google Maps display adapter architecture (Step 4)

### 11.1 What exists today (inspected)

-   `Controls/GoogleMapView.cs`: bindable `InitialCenter`, `InitialZoom`,
    `SelectedPlace`. **No map-type (layer) property.**
-   `Platforms/Android/Handlers/GoogleMapViewHandler.cs` and
    `Platforms/iOS/Handlers/GoogleMapViewHandler.cs`: draw one marker at
    `SelectedPlace.Location`; never set `MapType`. The app therefore
    shows only Google's default (road) layer and has no satellite or
    hybrid mode.
-   `Controls/MapHostView.cs`: creates `GoogleMapView`, `NaverMapView` or
    `AMapMapView` from `MapPlace.Provider`; passes `Location` as centre
    and the place as `SelectedPlace`.
-   `ViewModels/LiveMapSearchViewModel.cs`:
    -   `GetEstablishedDisplayDatum` (line 470): Google → `Wgs84`; others
        null.
    -   `TryPrepareForProvider` (line 485): makes a display copy; AMap +
        GCJ-02 passes through; AMap + WGS-84 converts WGS-84 → GCJ-02
        (Stage 14B approximate pin); NAVER passes WGS-84 through; for
        Google, a GCJ-02 place is converted GCJ-02 → WGS-84 (lines
        554–572).
    -   `PrepareGoogleFallback` (line 580), `DisplayPlace`,
        `FallbackPlace`.
-   `Models/MapPlace.cs`: `Location`, `CoordinateSystem` (default
    `Wgs84`), `SearchSource`, `Provider`, `WithLocation(...)`.
-   `Services/ICoordinateConversionService.cs` /
    `CoordinateConversionService.cs`: unchanged and reused as is.
-   `Services/GooglePlacesDestinationSearchService.cs`: sets `Location`
    but not `CoordinateSystem`, so every Google result is `Wgs84` by
    default, including mainland-China results.

Implication: under the candidate policy, today's Google road-layer path
for a GCJ-02 place (convert to WGS-84) would place the pin about 360 m
from Google's own building. That path is currently unreachable because
AMap search is disabled (AGENTS.md section 7.4), so no GCJ-02 place
reaches the Google map today.

### 11.2 Proposed components (names are proposals, not existing types)

| Component | Folder | Responsibility |
|---|---|---|
| `GoogleMapLayer` enum: `Road`, `Satellite`, `Hybrid`, `Terrain` | `Models/` | Provider-specific display option, no SDK types |
| `GoogleMapPlacement` (immutable): `Place` (the display copy, original datum kept), `RoadPosition`, `ImageryPosition`, `IsApproximate`, `Notice` | `Models/` | Holds both representations, computed once |
| `IGoogleMapPlacementService` / `GoogleMapPlacementService` | `Services/` | Builds a placement from a `MapPlace`; the only place that decides GCJ-02 vs WGS-84 for Google; calls `ICoordinateConversionService` at most once |
| `GoogleMapView.MapLayer` and `GoogleMapView.Placement` bindable properties | `Controls/` | Carry layer and placement to the handler |
| Handler changes (Android, iOS) | `Platforms/*/Handlers/` | Set the native map type; pick `RoadPosition` or `ImageryPosition` by layer; never convert |
| Layer selector in the Live Map Search page; `SelectedGoogleLayer` property and command in the ViewModel | `Views/`, `ViewModels/` | Runtime layer switching |

### 11.3 Data flow

```
search result (MapPlace, CoordinateSystem as produced, never modified)
  → LiveMapSearchViewModel.TryPrepareForProvider (provider = Google)
      → IGoogleMapPlacementService.Create(place)
          → ICoordinateConversionService (one conversion, if needed)
          → GoogleMapPlacement { RoadPosition, ImageryPosition, ... }
  → MapHostView / fallback GoogleMapView: Placement + MapLayer
  → GoogleMapViewHandler: MapType = layer;
      marker at (layer is Satellite ? ImageryPosition : RoadPosition)
```

### 11.4 Coordinate selection inside the placement service

| Input | Coverage of GCJ-02 position | RoadPosition | ImageryPosition |
|---|---|---|---|
| GCJ-02 (AMap-sourced, test data) | Covered | original GCJ-02 | GCJ-02 → WGS-84 (one conversion) |
| GCJ-02 | Near boundary / outside / conversion fails | original | none (no pin on satellite; notice) |
| WGS-84, `SearchSource` = Naver | any | original | original (never converted) |
| WGS-84, Google Places, outside China | n/a | original | original |
| WGS-84, Google Places, mainland China | Covered | **Blocked on question 14.1**; until resolved: original | original |

The Google Places row stays unchanged until the datum of Google Places
coordinates in mainland China is established. If they turn out to be
road-layer-aligned (GCJ-02-like), the correct fix is to tag them
`Gcj02` at the source, after which the first row applies; if they are
truly WGS-84, the road position is the WGS-84 → GCJ-02 conversion.
Neither may be assumed.

### 11.5 Requirements check

| Requirement | How it is met |
|---|---|
| 1–3 Preserve GCJ-02, WGS-84 and datum metadata | Source `MapPlace` untouched; placement keeps both positions and the original `CoordinateSystem` |
| 4 Conversion separate from display | Only the placement service calls `ICoordinateConversionService`; handlers only select |
| 5 Google-specific logic contained | Placement service and layer enum are Google-only; MapHostView passes them only to `GoogleMapView` |
| 6 AMap and NAVER unaffected | AMap and NAVER branches of `TryPrepareForProvider`, their controls and handlers are not touched |
| 7 No double conversion | Placement computed once per selected result; layer switch reselects, never reconverts; the replaced Google branch (lines 554–572) is the only existing Google conversion |
| 8 NAVER WGS-84 never converted | Explicit `SearchSource == Naver` pass-through, plus NAVER results are in KR and outside coverage |
| 9 Non-China unchanged | Outside coverage both positions equal the original |
| 10 Runtime layer switching | `MapLayer` property change re-runs the marker update in the handler with the precomputed positions |

### 11.6 Error handling

Follow the existing pattern: never show a pin in a datum the layer does
not use. If the representation for the current layer is unavailable
(conversion `OutsideCoverage`, `NearCoverageBoundary`, `NotConverged`),
show no pin for that layer and a status message, and keep the camera on
the available position. Conversion statuses are reported, not thrown, as
today.

## 12. Implementation proposal (Step 5) — not implemented

### 12.1 Files likely affected

New:
-   `TravelApp/Models/GoogleMapLayer.cs`
-   `TravelApp/Models/GoogleMapPlacement.cs`
-   `TravelApp/Services/IGoogleMapPlacementService.cs`
-   `TravelApp/Services/GoogleMapPlacementService.cs`

Modified:
-   `TravelApp/MauiProgram.cs` (register the placement service, singleton,
    stateless)
-   `TravelApp/Controls/GoogleMapView.cs` (`MapLayer`, `Placement`)
-   `TravelApp/Controls/MapHostView.cs` (pass layer and placement to
    `GoogleMapView` only)
-   `TravelApp/Platforms/Android/Handlers/GoogleMapViewHandler.cs`
-   `TravelApp/Platforms/iOS/Handlers/GoogleMapViewHandler.cs`
-   `TravelApp/ViewModels/LiveMapSearchViewModel.cs` (Google branch of
    `TryPrepareForProvider`, `PrepareGoogleFallback`, layer state and
    command)
-   `TravelApp/Views/LiveMapSearchPage.xaml` (layer selector, bindings)
-   After approval and validation: `AGENTS.md` section 7.3 rule 9,
    `docs/map-provider-architecture.md` section 3, `docs/project-tracker.md`

Not affected: `CoordinateConversionService`, `ICoordinateConversionService`,
`RectangleGcj02CoverageRegion`, coverage options, all AMap and NAVER
controls, handlers and services, the AMap binding and packaging, NAVER
API HUB wiring, credentials, signing.

### 12.2 Reused

`ICoordinateConversionService`, `CoordinateConversionResult` and its
statuses, `MapPlace.WithLocation`, `MapPlace.CoordinateSystem` and
`SearchSource`, `GeoCoordinate`, `MapHostView`, `GoogleMapView` and both
handlers, the existing `DisplayPlace` / `FallbackPlace` binding pattern.

### 12.3 Interface changes

-   New `IGoogleMapPlacementService.Create(MapPlace place) → GoogleMapPlacement`.
-   `GoogleMapView` gains two bindable properties; `SelectedPlace` kept
    for the Home page and demo pages (placement null → current
    behaviour).
-   No change to `ICoordinateConversionService`, `IMapProvider`,
    `IDestinationSearchService` or `MapPlace`.

### 12.4 Risks and edge cases

1.  Google Places datum in China unknown (section 14.1): could produce a
    360 m error if assumed wrong. Mitigated by leaving that row unchanged.
2.  Android `GetMapAsync` is asynchronous: a layer set before the map is
    ready must be applied in `OnMapReady`.
3.  The handler currently recreates the map control on every place
    change (MapHostView); the layer must be held in the ViewModel, not the
    control, so it survives result changes.
4.  Camera: on a layer switch, recentre on the newly selected position or
    the pin may appear to jump off-screen at high zoom.
5.  Places straddling the coverage edge (Shenzhen/Hong Kong, Zhuhai/Macau,
    the known Ruili/Heihe/Mohe boundary defect) get no imagery position.
6.  Labels: users may read "approximate" as an error; wording needs owner
    approval.
7.  iOS has never been built; iOS changes cannot be validated yet.

### 12.5 Regression test plan

No test project exists (creating one needs approval). Proposed:

-   Scratch harness (outside the repository, as in Stage 4A) for the
    pure placement service: the eight GCJ-02 locations (road = original
    exact; imagery = TripTrace output to full precision), a NAVER Seoul
    result (both positions unchanged), Paris and Singapore (unchanged),
    Hong Kong and Macau (no conversion), boundary cases.
-   Android device matrix (S22 and emulator), Release-signed APK only when
    authorised: China place on road, satellite, hybrid, switching each
    way several times; South Korea NAVER result (map unchanged); Google
    result in Japan and Singapore with all layers; Google CN result
    switched to AMap (Stage 14B behaviour unchanged); fallback map.
-   Confirm by diff that no AMap or NAVER file changed.

### 12.6 Android and iOS

-   Android: `GoogleMap.MapType` with `GoogleMap.MapTypeNormal`,
    `MapTypeSatellite`, `MapTypeHybrid`, `MapTypeTerrain`.
-   iOS: `Google.Maps.MapView.MapType` with `MapViewType.Normal`,
    `Satellite`, `Hybrid`, `Terrain`.
-   Both handlers implement identical selection; iOS validation remains
    blocked (never built, no iOS credentials).

### 12.7 Behaviour summary

-   Road: pin at road position. Satellite: imagery position. Hybrid: road
    position (recommendation 10.2) with notice. Terrain: road position.
-   Mainland China boundary: only `Covered` GCJ-02 positions get two
    positions; everything else keeps one.
-   Non-China: identical to today on all layers.
-   AMap and NAVER: no code path changes.

### 12.8 Zero-cost compliance

Offline conversion with the existing service; Google map types are part
of the Maps SDK already in use, with no additional API or charge; no
paid dataset, API, trial or hosting. Validation uses documented Google
Maps URLs and AMap's public website manually.

## 13. Independent geographical accuracy validation plan (Step 6)

Separate from the Google display experiment; reviewed against the
register (sections 1–9). No data collected, no status changed.

### 13.1 What is being measured

Measurement A per location: distance between the TripTrace WGS-84 output
for the AMap-supplied GCJ-02 point and an independent WGS-84 position of
the same physical point. This error combines (a) where AMap placed the
POI and (b) the conversion error; the two cannot be separated without a
GCJ-02 reference of the same physical point.

### 13.2 Physical reference points

For each location, define before any reference is sought: one point (for
example "centre of the South Gate entrance arch"), a description and
reason, and the AMap source point it is assumed to represent. Where the
POI is an area (006 station, 007 summit), choose a small unambiguous
feature (main entrance; Golden Buddha statue base). Record in the
register's "Physical reference point" field.

### 13.3 Independent WGS-84 sources (zero cost)

| Source | Use | Typical uncertainty (to be documented per point) |
|---|---|---|
| On-site phone GNSS reading (owner visit; average several minutes; open-sky side of the entrance) | Primary, when a visit is possible | about 3–10 m open sky; worse in urban canyons (Chunxi Road) |
| OpenStreetMap feature position | Cross-check only, compare not take (assessment §3) | undocumented; estimate from tracing quality |
| Copernicus GRI imagery | Deferred; only if the above are insufficient | imagery better than 6 m plus picking error on 10 m pixels |

Not acceptable as independent references: Google Maps (road layer in
China is GCJ-02 derived), AMap, any GCJ-02 tool, LDDGO.

### 13.4 Uncertainty and error

-   Per reference: U95 = √(source² + picking² + point-definition²),
    documented with the reasoning for each term.
-   Error: haversine distance (radius 6,371,008.8 m) between the
    TripTrace WGS-84 output and the reference.
-   Thresholds, per location, never averaged:
    -   error + U95 < 30 m: preferred;
    -   error + U95 < 100 m but not < 30 m: accepted, investigate;
    -   error − U95 ≥ 100 m: fail;
    -   otherwise: inconclusive, improve the reference.
-   Dataset passes only if all eight are below 100 m. Status changes to
    Verified only with owner approval.

### 13.5 Why LDDGO is not ground truth

LDDGO implements the same publicly reconstructed formula (single-step
inverse). Agreement within 0.4–0.8 m shows that two implementations of
the same mathematics agree; it says nothing about where the physical
place is. A shared formula error would be invisible.

### 13.6 Why Google alignment cannot prove accuracy

Google's China road layer is itself GCJ-02-derived, so a GCJ-02 pin
aligning with it shows only datum consistency. A WGS-84 pin aligning with
Google imagery shows consistency with Google's imagery georeferencing,
which is undocumented for this purpose; and the comparison is visual
(estimates of tens of metres at best). Google evidence belongs to
Measurement B (display alignment), not Measurement A.

## 14. Limitations and unresolved questions

1.  **Datum of Google Places coordinates in mainland China** (new, high
    impact). The app tags them WGS-84. If they are road-layer-aligned,
    the existing Stage 14B AMap converted pin is offset by about 360 m and
    the adapter must not convert them again. Proposed test: compare a
    Google Places result for Plaza Central with AMap's position for the
    same POI (on the AMap website), or show the Google CN result on the
    app's AMap map and compare with AMap's own POI marker.
2.  Browser run limits: visual estimates only (±50 m at best); four
    locations, all in Sichuan; probable identifications at 001 and 002;
    no station footprint on Google's road map at 006; terrain striping
    at 007; Directions tested at one location. Satellite comparisons
    for 006 and 007 were read through the hybrid view (pin hidden with
    labels off).
2a. 007: the supplied point is ≈ 90–100 m from the Golden Buddha on
    both layers; its intended physical reference point must be defined
    before Measurement A.
3.  AMap's exact numerical POI coordinates were never independently
    retrieved; the supplied values are rounded to 4 decimal places (about
    ±5–10 m).
4.  The one preliminary observation has no screenshot available here.
5.  Whether Google's offset is uniform (Emei terrain, rural areas).
6.  Hybrid priority is a UX judgement needing owner decision.
7.  iOS untested; no test project; Smart App Control blocks unsigned
    test executables.

## 15. Self-review

| Check | Result |
|---|---|
| A. Tested coordinates correct | Pass: the eight inputs in the harness match the brief exactly |
| B. GCJ-02 values preserved | Pass: no stored value was changed; register unchanged (hash) |
| C. WGS-84 via existing implementation | Pass: repository service compiled by link, default options, unmodified |
| D. Four combinations at four locations | **Pass** (browser run): 16 combinations plus hybrid, at 001, 002, 006, 007. Satellite combinations for 006 and 007 read with labels on (method in 3.2a) |
| E. Screenshots support observations | **Pass**: every observation in sections 5, 6 and 9 cites a screenshot that was inspected; identifications that are only probable are labelled so |
| E2. Coordinates entered (browser run) | Pass: Google's read-back of each coordinate checked against the input; WGS-84 values are the section 4 outputs, not re-generated |
| E3. Privacy | Pass: account history panel and avatar cropped or masked; one device name masked; no personal search URLs recorded |
| F. Estimates not presented as measurements | Pass: preliminary values labelled visual; computed values labelled calculations |
| G. Assumptions separated | Pass: preliminary, calculated and assumed items labelled |
| H. Policy follows evidence | Pass: raised to "supported, moderate confidence" only after 4/4 consistent observations; limits stated |
| I. No conflict with provider architecture | Pass: Google-only additions; routing rules in AGENTS.md 7.3 unchanged |
| J. AMap and NAVER protected | Pass: no files of theirs in the proposal's change list |
| K. Zero cost | Pass |
| L. No code, conversion, boundary or config change | Pass (see section 16) |
| M. No unrelated documentation changed | Pass: only this report and the new screenshot folder |
| N. No commit | Pass |
| O. Untracked files preserved | Pass: hashes unchanged |

## 16. Final recommendations

1.  (Done in the browser run.) Steps 1, 2 and the Directions test were
    completed; the four locations agree.
2.  Before any adapter work, resolve question 14.1 (Google Places datum
    in China), because it may also affect the live Stage 14B AMap pin.
    The Directions result makes this more urgent.
3.  Adopt road = GCJ-02, satellite = WGS-84, hybrid = road priority as
    the working policy (moderate confidence); optionally add one or two
    locations outside Sichuan before implementation.
4.  If confirmed, implement the design in sections 11–12 behind owner
    approval; no change to the conversion service or boundaries is
    needed.
5.  Start Measurement A by defining the eight physical reference points
    (section 13.2); consider an on-site GNSS visit as the primary
    zero-cost reference. Keep Copernicus deferred.
