# GCJ-02 Eight-Location Master Validation Register

Status as of 2026-11-30. Documentation only: this register is the
authoritative record for validating the app's GCJ-02 ↔ WGS-84 conversion
(`Services/CoordinateConversionService.cs`). It does not change any code,
dataset or map-provider behaviour.

## 1. Scope and decisions

-   These eight Chengdu / Emei Mountain locations are the approved
    validation dataset (owner decision, 2026-11-30). They replace the
    original 15-location dataset and the historical 16-location
    CN001–CN016 register, which are superseded and must not be restored.
-   The repository's 15-entry placeholder `ChinaTestLocationDataset`
    (commit `49279d3`) is superseded by this decision but has not been
    changed; any change to it needs separate approval.
-   The original coordinates below are the owner-supplied values,
    recorded exactly as supplied (latitude, longitude; 4 decimal places).
    Never round, recalculate, convert or overwrite them.
-   Coordinate source: AMap, from the AMap online search website
    https://www.amap.com/ssr/search (owner-stated provenance). Specific
    search URLs are deliberately not recorded.
-   Expected coordinate system: GCJ-02, based on AMap's documented
    convention. Not independently verified.
-   Independent WGS-84 references and all accuracy measurements are
    outstanding. No location is verified.

## 2. Accuracy acceptance rules

| Horizontal error | Classification |
|---|---|
| Under 30 m | Preferred result |
| 30 m to under 100 m | Accepted, but requires investigation and a documented explanation |
| 100 m or greater | Failure |

-   Assess every location independently.
-   Never use an average (or any aggregate) to conceal an individual
    location's failure.
-   The dataset passes only if all eight locations are under 100 m.
-   Dataset-level figures (minimum, average, maximum, counts per class)
    may be reported in addition to, never instead of, the individual
    results.

## 3. Measurement A — conversion mathematics

Evaluates the conversion implementation.

1.  Convert each location's AMap GCJ-02 coordinate to WGS-84 with the
    app's conversion (`ConvertGcj02ToWgs84`).
2.  Compare the result with an independently obtained WGS-84 reference
    for the same physical reference point.
3.  Never calculate the independent reference with our own conversion
    algorithm (or any GCJ-02 inverse); it must come from an independent
    source with a documented datum.
4.  Record the conversion output, convergence status and the horizontal
    distance error for every location, and classify it with the rules in
    section 2.

The inverse algorithm's convergence residual measures numerical
convergence only, not geographical accuracy.

## 4. Measurement B — map rendering alignment

Evaluates whether coordinates align correctly with Google Maps in
mainland China. Separate from Measurement A.

1.  Compare the Google Maps **road layer** against AMap.
2.  Separately compare the Google Maps **satellite layer** against AMap.
3.  Observe AMap on a separate device.
4.  Record the result independently for each of the eight locations.
    Never combine road-layer and satellite-layer results into one result.
5.  Purpose: establish whether converted or unconverted coordinates align
    correctly with Google Maps in mainland China. When both are tested,
    record the converted-coordinate and unconverted-coordinate
    observations separately within each layer's field, stating which was
    used.
6.  Record the observation date, device and method. Visual-only
    comparisons are marked approximate, with their uncertainty.

## 5. Verification statuses

| Status | Meaning |
|---|---|
| Pending | Source information not yet available |
| Source Identified | Coordinate source known; nothing independently verified yet |
| Awaiting Verification | Independent WGS-84 reference obtained; measurements outstanding or under review |
| Verified | Physical point, datum, provenance and both measurements checked |
| Rejected | Record unusable (for example wrong point or unreliable source) |

All eight locations start as **Source Identified** (AMap source known).
None may be marked Verified until the physical reference point, the
independent WGS-84 reference (with datum and provenance) and both
measurements have been checked.

## 6. Summary

| ID | English name | Chinese name | Original lat | Original lon | Status |
|---|---|---|---|---|---|
| 001 | CHENGDU RESEARCH BASE OF GIANT PANDA BREEDING (SOUTH GATE) | 成都大熊猫繁育研究基地(南门) | 30.7322 | 104.1456 | Source Identified |
| 002 | CHENGDU PLAZA CENTRAL | 成都中环广场 | 30.6561 | 104.0719 | Source Identified |
| 003 | DAQI TEA HOUSE HAOJIE CHUNXIAO | 大旗茶馆豪杰春宵 | 30.6605 | 104.0502 | Source Identified |
| 004 | DAMIAO HOT POT THEATRE | 大妙·火锅剧场 | 30.6702 | 104.1231 | Source Identified |
| 005 | BAOSHIFU PASTRY (CHUNXI ROAD BRANCH) | 鲍师傅糕点(春熙路店) | 30.6560 | 104.0736 | Source Identified |
| 006 | CHENGDU EAST RAILWAY STATION | 成都东站 | 30.6286 | 104.1408 | Source Identified |
| 007 | EMEI MOUNTAIN-GOLD TOP | 峨眉山-金顶 | 29.5201 | 103.3374 | Source Identified |
| 008 | CHENGDU CHUNXI ROAD VOCO HOTEL | 成都春熙路voco酒店 | 30.6557 | 104.0720 | Source Identified |

Dataset result: **not assessed** (no measurements yet).

## 7. Location records

Fields common to all eight unless stated otherwise:

-   Coordinate source: AMap.
-   Source website: https://www.amap.com/ssr/search
-   Expected coordinate system: GCJ-02 (not independently verified).
-   Original coordinate precision: 4 decimal places as supplied (about
    ±5.5 m from rounding alone); positional accuracy of the AMap point
    not verified.

### 001 — CHENGDU RESEARCH BASE OF GIANT PANDA BREEDING (SOUTH GATE)

| Field | Value |
|---|---|
| Location ID | 001 |
| English name | CHENGDU RESEARCH BASE OF GIANT PANDA BREEDING (SOUTH GATE) |
| Chinese name | 成都大熊猫繁育研究基地(南门) |
| Original latitude | 30.7322 |
| Original longitude | 104.1456 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | South Gate (南门), as named; exact point not yet defined or verified |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | Same site as superseded CN009, but this record's point is the South Gate. |

### 002 — CHENGDU PLAZA CENTRAL

| Field | Value |
|---|---|
| Location ID | 002 |
| English name | CHENGDU PLAZA CENTRAL |
| Chinese name | 成都中环广场 |
| Original latitude | 30.6561 |
| Original longitude | 104.0719 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | — |

### 003 — DAQI TEA HOUSE HAOJIE CHUNXIAO

| Field | Value |
|---|---|
| Location ID | 003 |
| English name | DAQI TEA HOUSE HAOJIE CHUNXIAO |
| Chinese name | 大旗茶馆豪杰春宵 |
| Original latitude | 30.6605 |
| Original longitude | 104.0502 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | — |

### 004 — DAMIAO HOT POT THEATRE

| Field | Value |
|---|---|
| Location ID | 004 |
| English name | DAMIAO HOT POT THEATRE |
| Chinese name | 大妙·火锅剧场 |
| Original latitude | 30.6702 |
| Original longitude | 104.1231 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | — |

### 005 — BAOSHIFU PASTRY (CHUNXI ROAD BRANCH)

| Field | Value |
|---|---|
| Location ID | 005 |
| English name | BAOSHIFU PASTRY (CHUNXI ROAD BRANCH) |
| Chinese name | 鲍师傅糕点(春熙路店) |
| Original latitude | 30.6560 |
| Original longitude | 104.0736 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | — |

### 006 — CHENGDU EAST RAILWAY STATION

| Field | Value |
|---|---|
| Location ID | 006 |
| English name | CHENGDU EAST RAILWAY STATION |
| Chinese name | 成都东站 |
| Original latitude | 30.6286 |
| Original longitude | 104.1408 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | — |

### 007 — EMEI MOUNTAIN-GOLD TOP

| Field | Value |
|---|---|
| Location ID | 007 |
| English name | EMEI MOUNTAIN-GOLD TOP |
| Chinese name | 峨眉山-金顶 |
| Original latitude | 29.5201 |
| Original longitude | 103.3374 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | Mountain-top site; the exact point must be defined before a reference is collected. |

### 008 — CHENGDU CHUNXI ROAD VOCO HOTEL

| Field | Value |
|---|---|
| Location ID | 008 |
| English name | CHENGDU CHUNXI ROAD VOCO HOTEL |
| Chinese name | 成都春熙路voco酒店 |
| Original latitude | 30.6557 |
| Original longitude | 104.0720 |
| Coordinate source | AMap |
| Source website | https://www.amap.com/ssr/search |
| Expected coordinate system | GCJ-02 (not independently verified) |
| Physical reference point | Not yet defined (AMap point as supplied; not verified) |
| Independent WGS-84 reference (lat, lon) | Outstanding |
| WGS-84 reference source and URL | Outstanding |
| Reference retrieval date | Outstanding |
| Reference coordinate precision | Outstanding |
| Reference positional uncertainty | Outstanding |
| Measurement A conversion output | Not measured |
| Measurement A distance error | Not measured |
| Measurement B road layer | Not measured |
| Measurement B satellite layer | Not measured |
| Verification status | Source Identified |
| Remarks and evidence | Same property as superseded CN016. |

## 8. Supplementary algorithm comparison: LDDGO vs TripTrace (Stage 4A.2)

This section records **algorithm agreement only** (validation concept A in
section 9). It is supplementary evidence about the conversion algorithm and
is **not** independent geographical ground truth. It does not change any
location's Measurement A or Measurement B fields or its verification status.

Method:

-   LDDGO (https://www.lddgo.net/en/convert/coordinate) was used manually
    through its visible website interface by the owner. No paid account,
    VIP feature or API was used. LDDGO is not a production dependency.
-   Input system GCJ-02, output system WGS-84, precision setting 15. Each
    of the eight locations was converted individually, using the original
    coordinates in section 6.
-   TripTrace outputs were produced by the existing
    `CoordinateConversionService.ConvertGcj02ToWgs84` with default options
    (iterative inverse correction, 0.1 m convergence tolerance, at most 20
    iterations). Every location converged in 2 iterations.
-   Differences were calculated as haversine distances with a mean Earth
    radius of 6,371,008.8 m.
-   LDDGO's outputs matched the common single-step inverse formula
    (WGS-84 ≈ 2 × GCJ-02 − forward(GCJ-02)). Independently, the agent's
    own calculation of TripTrace against that single-step formula gave the
    same distances to 3 decimal places. LDDGO's raw output coordinates are
    not reproduced in this register.

| ID | TripTrace WGS-84 longitude | TripTrace WGS-84 latitude | LDDGO vs TripTrace (m) |
|---|---|---|---|
| 001 | 104.14308871141495 | 30.734600785719042 | 0.695 |
| 002 | 104.06938606397405 | 30.65851625453828 | 0.446 |
| 003 | 104.0477336020967 | 30.662951803079853 | 0.764 |
| 004 | 104.12056441735274 | 30.67260177419028 | 0.443 |
| 005 | 104.07108325981109 | 30.658414176193393 | 0.418 |
| 006 | 104.13828632472415 | 30.63104079097224 | 0.637 |
| 007 | 103.3352436225273 | 29.52276043410792 | 0.660 |
| 008 | 104.06948591307481 | 30.65811630080481 | 0.444 |

The TripTrace coordinates above are algorithm outputs, not verified WGS-84
positions.

Summary:

-   8 locations compared; 0 identical coordinate pairs.
-   Minimum difference 0.418 m; maximum 0.764 m; mean approximately
    0.563 m. All differences are sub-metre.

Interpretation: the differences are consistent with the two inverse
methods (TripTrace's iterative correction vs LDDGO's single-step
approximation). TripTrace's iterative method has better round-trip
consistency (round-trip error 0.2–2.4 mm, against about 0.4–0.8 m for the
single-step method). This does not prove real-world geographical accuracy.

The conversion algorithm and region boundaries remain unchanged.

## 9. Validation concepts (kept separate)

| Concept | Compares | Status for the eight locations |
|---|---|---|
| A. Algorithm agreement | LDDGO vs TripTrace conversion output | Done (section 8); supplementary only |
| B. Geographic accuracy (Measurement A, section 3) | Independent WGS-84 reference vs TripTrace converted output | Not measured; independent WGS-84 references outstanding |
| C. Map display alignment (Measurement B, section 4) | Google road layer and Google satellite layer vs AMap | Not measured (road and satellite) |

The LDDGO comparison supports concept A only. All eight locations remain
**Source Identified**. Candidate sources for independent WGS-84 references
are assessed in `docs/gcj02-independent-reference-source-assessment.md`.
