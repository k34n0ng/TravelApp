# AGENTS.md --- TravelApp

Repository-level guidance for AI coding agents working on this project.

Read this file before making changes. Preserve the existing architecture
and project conventions. When a requirement or architectural choice is
not defined here, do not silently invent one; ask the human or propose
options first.

## 1. Project Overview

TravelApp is a .NET 10 .NET MAUI single-project application.

-   Language: C#
-   UI: XAML
-   Application pattern: MVVM
-   Dependency injection: built-in
    `Microsoft.Extensions.DependencyInjection`
-   Navigation: .NET MAUI Shell
-   Primary platforms: Android and iOS
-   Additional targets: Mac Catalyst and Windows
-   Source control: Git
-   AI-assisted development: Cursor + Cline
-   AI routing used by the development environment: OmniRoute through
    its OpenAI-compatible endpoint

Current project structure:

``` text
TravelApp/                 # repository root
├── AGENTS.md
├── TravelApp.slnx
├── .gitignore
├── docs/                  # architecture record and project tracker
├── scripts/               # non-secret validation scripts
├── TravelApp.AMap.Android/      # AMap Android binding (map rendering only)
├── TravelApp.NaverMaps.Android/ # NAVER Maps Android binding
└── TravelApp/             # MAUI project
    ├── TravelApp.csproj
    ├── MauiProgram.cs
    ├── App.xaml
    ├── App.xaml.cs
    ├── AppShell.xaml
    ├── AppShell.xaml.cs
    ├── MainPage.xaml
    ├── MainPage.xaml.cs
    ├── Models/
    ├── Services/
    ├── ViewModels/
    ├── Views/
    ├── Platforms/
    ├── Properties/
    └── Resources/
```

`Models/`, `Services/`, `ViewModels/`, and `Views/` are intentional
application folders. Keep new files in the folder whose responsibility
matches the file.

## 2. Technology and Targeting

The current project targets:

-   `net10.0-android` --- minimum Android version 21
-   `net10.0-ios` --- minimum iOS version 15
-   `net10.0-maccatalyst` --- minimum version 15
-   `net10.0-windows10.0.19041.0` on Windows

The project uses:

-   `<UseMaui>true</UseMaui>`
-   `<SingleProject>true</SingleProject>`
-   nullable reference types
-   implicit usings
-   XAML source generation via `MauiXamlInflator=SourceGen`

Android and iOS are the primary platforms. User-facing features should
be designed and verified for both before being considered complete.

Visual Studio 2026 is the primary build/debug environment.

Do not change target frameworks, minimum platform versions, application
ID, or MAUI configuration without human approval.

## 3. Core Architecture Principles

### 3.1 MVVM

Use MVVM for application features.

-   Views belong in `Views/`.
-   ViewModels belong in `ViewModels/`.
-   Models and provider-agnostic DTOs belong in `Models/`.
-   Application services and their interfaces belong in `Services/`.
-   ViewModels should contain presentation state, commands, and
    orchestration logic.
-   ViewModels must remain independent of concrete UI controls.
-   Do not store references to `Page`, `View`, `Button`, `Entry`, `Map`,
    or other UI elements in ViewModels.
-   Prefer bindings and commands over code-behind event handlers.
-   Use compiled bindings with `x:DataType` where practical.
-   Keep View code-behind thin. It may contain `InitializeComponent()`,
    constructor injection, and genuinely UI-specific handlers that
    delegate to the ViewModel.

The existing template `MainPage.OnCounterClicked` pattern is an example
of code that should be migrated to the project's MVVM approach when the
page is developed.

### 3.2 Dependency Injection

`MauiProgram.cs` is the application's composition root.

-   Register application services and ViewModels through
    `builder.Services` in `MauiProgram.CreateMauiApp()`.
-   Use constructor injection.
-   Do not instantiate application services with `new` inside ViewModels
    or Views.
-   Depend on service interfaces rather than concrete implementations.
-   Choose DI lifetimes deliberately based on the service's
    responsibilities and state.
-   Do not introduce another dependency-injection container without
    human approval.

Views should normally communicate with ViewModels through bindings and
commands. Views should not become a second service layer.

### 3.3 Services

Services should isolate external systems and application infrastructure
from ViewModels.

Examples include:

-   web/API access
-   persistence
-   authentication
-   location
-   mapping
-   platform capabilities

Service interfaces should expose application-oriented, provider-agnostic
contracts where appropriate.

Do not leak SDK-specific types into ViewModels when an application-level
abstraction can be used.

## 4. MAUI and XAML Rules

-   Use the existing single-project MAUI structure.
-   Keep shared application code outside `Platforms/` unless it is
    genuinely platform-specific.
-   Keep platform-specific implementations under the appropriate
    `Platforms/<Platform>/` folder.
-   Use XAML as the primary UI declaration mechanism.
-   Keep `x:Class` and C# namespace/class declarations consistent.
-   Preserve the project's XAML source-generation configuration.
-   Do not manually implement XAML loading or generated plumbing such as
    `LoadFromXaml` or `FindByName` as a workaround.
-   Prefer compiled bindings (`x:DataType`) for ViewModel-bound views.
-   Do not block the UI thread. Use asynchronous APIs and
    `async`/`await` for I/O and other asynchronous work.
-   Use MAUI/.NET APIs before reaching for platform-specific APIs when
    the framework already provides the required capability.
-   Put shared colors, styles, templates, and other reusable resources
    in `Resources/Styles/` or the appropriate resource folder.
-   Avoid duplicating global styles inline on individual pages.
-   Follow current .NET MAUI APIs and avoid obsolete APIs when
    implementing new code.

## 5. Navigation

`AppShell` is the navigation host.

-   Prefer Shell routes and `Shell.Current.GoToAsync(...)` for
    application navigation.
-   Do not introduce a second primary navigation architecture.
-   Do not use `Navigation.PushAsync`/`PushModalAsync` as the
    application's primary navigation mechanism unless there is a
    specific approved reason.
-   Keep navigation decisions out of reusable service classes.
-   If navigation requires platform-specific behavior, isolate that
    behavior appropriately rather than scattering platform checks
    through ViewModels.

## 6. Android and iOS Platform Code

Platform-specific code belongs under `Platforms/Android/`,
`Platforms/iOS/`, `Platforms/MacCatalyst/`, and `Platforms/Windows/`.

-   Keep platform-specific APIs out of shared Models and ViewModels.
-   Prefer platform-specific implementations or partial classes over
    large `#if ANDROID` / `#if IOS` blocks in shared files.
-   Use conditional compilation only where it materially improves the
    implementation.
-   Modify platform entry points only when the requested feature
    actually requires it.
-   Keep platform entry points, manifests, and permission declarations
    minimally changed and intentional.
-   Preserve `MauiProgram.CreateMauiApp()` wiring.
-   For map/location functionality, add permissions only when the
    feature requires them.
-   Verify Android and iOS behavior for user-facing features.

## 7. Map Provider Architecture --- Guardrails Only

The application is expected to support Google Maps, AMap, and Naver
Maps.

Sections 7.3 and 7.4 record the approved provider routing, fallback and
AMap usage decisions (Stages 13–16B). The wider map architecture beyond
those decisions (section 13) is still open. Section 13.1 records the
Step 13.7 decisions and section 13.2 the work implemented after it. This
section describes the current implementation status and the guardrails
that apply to all further map work. Detailed design, packaging and
validation evidence: `docs/map-provider-architecture.md`. Stage status:
`docs/project-tracker.md`.

### 7.1 Current Implementation Status

Existing code documents current state only. It is not, by itself,
approval of the wider map design. Much of the map work below is
uncommitted in the working tree (see `docs/project-tracker.md`).

Implemented (Android):

-   Provider-agnostic models: `MapPlace` (with `CoordinateSystem` and
    `SearchSource`), `GeoCoordinate`, `MapSearchRequest`,
    `MapProviderType` (`Google`, `AMap`, `Naver`).
-   Live destination search (`IDestinationSearchService` =
    `RoutedDestinationSearchService`): Google Places API (New) Text
    Search discovery, then country routing (section 7.3).
-   South Korea local search: `NaverPlaceSearchService` calls NAVER API
    HUB Search Local (section 7.3, rule 8). PROTOTYPE: it works only in
    Android builds that opt in with `MerbyteNaverApiHubPrototype=true`
    (section 8.2); other builds report "not configured" and use the
    Google Places fallback.
-   Live Map Search page layout (Stage 16B.3): only the search bar and
    the provider-button row (since Task A, together with the Google
    layer-button row) are content-sized; status messages and the
    result list share one star-sized region with their own scrolling, so
    the provider buttons and the map keep a fixed position.
-   Map rendering: `MapHostView` creates `GoogleMapView`,
    `NaverMapView` or `AMapMapView`. Android handlers exist for all
    three; AMap rendering is map-only (section 7.4).
-   Offline WGS-84 / GCJ-02 conversion and coverage classification
    (section 13.2), registered in `MauiProgram.cs` and used for display
    preparation only (section 7.3).
-   Google Maps layers (Task A, A2): Road (default), Satellite and
    Hybrid, selected with a Road / Satellite / Hybrid button row on the
    Live Map Search page. The buttons are enabled only while a Google
    map is shown; the chosen layer is kept across searches and provider
    switches for the life of the page (no persistent storage).
    Layer-specific pin positions come from the shared
    `IGoogleMapPlacementService` / `GoogleMapPlacementService` and
    `GoogleMapPlacement` (rules in section 7.3, rule 9); the satellite
    conversion is computed once, lazily. `GoogleMapView` (`MapLayer`,
    `Placement`) and `MapHostView` (`GoogleMapLayer`,
    `GooglePlacement`) pass them to the handlers. The Android and iOS
    `GoogleMapViewHandler`s set the native map type and move the camera
    on a layer switch only when the pin coordinate changes, keeping the
    zoom. Android was device-tested on the LG V40 (Task A3, passed); the
    iOS handler is implemented to the same behaviour but has not been
    built or tested.
-   Map button visual states (Task A3): the six Live Map Search map
    buttons (Google, NAVER, AMap; Road, Satellite, Hybrid) use the page's
    `MapButtonStyle`. Selected (the visible map or the active Google
    layer): existing `Primary` colour `#512BD4`, white text. Available
    (enabled, not selected): green `#66BB6A`, black text. Disabled:
    existing `Gray200`, black text. Selected takes precedence over
    available and disabled. The state comes from explicit ViewModel
    properties (`GoogleButtonState` … `HybridButtonState`,
    `Models/MapButtonVisualState`, attached `Controls/MapButtonState`),
    not from the platform Button `IsEnabled` property alone: an
    `IsEnabled`-based style trigger did not refresh when a command became
    available again on Android (defect found and fixed during Task A3).
    While AMap or NAVER is shown, the retained Google layer is not
    highlighted (all layer buttons disabled). Commands, enablement and
    selection logic are unchanged. Verified on the LG V40 (Task A3,
    passed after the fix).
-   Task A3 device verification (LG V40, Android 10; evidence and results
    in `docs/task-a3-android-device-test/README.md`): signed Release APK
    with the NAVER opt-in; NAVER Local Search and NAVER map display,
    Google Road/Satellite/Hybrid, AMap display and the six button states
    passed. Not yet verified: iOS (not built or tested), preservation of
    a non-default zoom on layer switch, and dark-mode contrast of the map
    buttons.
-   AMap Android binding `TravelApp.AMap.Android`
    (`com.amap.api:3dmap-location-search` `11.2.100_loc11.2.100_sea9.8.1`,
    pinned) with deterministic Release packaging of the ARM64 map
    library and its assets (section 7.4).

Present but not operational or not production:

-   `AMapDestinationSearchService` (AMap POI search): preserved but
    dormant; blocked by `AMapCapabilities` (section 7.4).
-   `GoogleMapProvider` / `NaverMapProvider` (`IMapProvider`): fixtures
    used only by the Home page and the temporary demo/test pages. No
    AMap `IMapProvider` is registered, so `IMapProviderResolver.Resolve("CN")`
    still throws; live search does not use `IMapProvider`.
-   iOS: no live search credential source (Google or NAVER API HUB), no
    AMap, and an iOS `NaverMapViewHandler` that references a NAVER iOS
    SDK not present in any project. iOS has not been built.

Present in the repository without an explicit architectural approval
record:

-   Google Maps SDKs: `Xamarin.GooglePlayServices.Maps` (Android) and
    `AdamE.Google.iOS.Maps` (iOS), referenced from `TravelApp.csproj`.
-   NAVER Maps Android SDK: the root-level
    `TravelApp.NaverMaps.Android` binding project
    (`com.naver.maps:map-sdk` 3.24.0 via `AndroidMavenLibrary`).

Validation: Android only; iOS has not been built or validated. AMap
rendering was validated natively on a physical ARM64 device (Samsung
Galaxy S22 Ultra, Stage 15) and earlier under ARM translation on an
x86_64 emulator. NAVER API HUB search results on NAVER Maps were
validated on the S22 (Stage 16B) and on the emulator (Stage 16B.3);
there is no captured HTTP-level trace of the app's NAVER requests.
Status and evidence per stage: `docs/project-tracker.md`.

### 7.2 Guardrails

-   Do not add, replace, upgrade, or remove any map SDK package or
    binding without approval (see section 9). This includes adding an
    AMap SDK or a NAVER iOS SDK, and changing the existing Google or
    NAVER packages/bindings.
-   Do not choose a new map control or SDK architecture unilaterally.
-   Do not put provider-specific SDK types into ViewModels or shared
    application models.
-   Keep provider-specific implementations behind the provider
    abstraction. Extend it through an approved change rather than
    bypassing it.
-   Keep provider selection configurable or otherwise swappable
    rather than hard-coded throughout the application.
-   Before changing the abstraction's shape, implementing AMap,
    implementing NAVER on iOS, or replacing fixture providers with
    live APIs, present the proposed interface changes, SDK/binding
    strategy, credential handling, and platform approach for human
    approval.

Do not treat an example interface name such as `IMapService` as an
already-approved design.

Approved abstraction changes (Task A, explicitly authorised by the
owner): `GoogleMapView` gained the `MapLayer` and `Placement` bindable
properties and `MapHostView` gained `GoogleMapLayer` and
`GooglePlacement`, passed to Google maps only. The guardrails above
still apply to any further change.

The AMap binding version, its extraction and packaging targets, the
`AMapCapabilities` settings, the NAVER API HUB endpoint and credential
wiring, and the `MerbyteNaverApiHubPrototype` opt-in fall under these
guardrails: do not change them without approval.

### 7.3 Provider Routing and Fallback Policy (Approved)

Map provider by destination country:

| Destination | Discovery | Displayed results (current) | Map provider |
|---|---|---|---|
| South Korea (`KR`) | Google Places | NAVER API HUB Search Local; Google Places fallback | NAVER Maps for NAVER results; Google Maps for the fallback |
| Mainland China (`CN`) | Google Places (coordinate treated as GCJ-02, rule 9) | Google Places (AMap search disabled, section 7.4) | Google Maps (layer-specific pin, rule 9); AMap map on request (original GCJ-02, no conversion) |
| All other countries | Google Places | Google Places | Google Maps |

Rules:

1.  Google Places (API (New) Text Search) always performs the initial
    discovery for every Live Map Search. No local provider runs before
    discovery has succeeded. Never send the query directly to a local
    provider without Google discovery.
2.  The destination country comes only from the structured `country`
    address component of a successful Google Places result (ISO 3166-1
    alpha-2). Never guess or infer it from text. A top result without a
    country gets no local search.
3.  A Google failure (including HTTP 403), authentication error or zero
    results is reported as such and never interpreted as mainland
    China. No local provider is called.
4.  South Korea: NAVER API HUB Search Local runs automatically (with the
    user's original query) when Google identifies `KR`, and supplies the
    displayed places, shown on NAVER Maps. If NAVER is not configured,
    fails (authentication, HTTP error, quota, timeout, malformed JSON),
    returns no result, returns no usable coordinates, or returns nothing
    within the relevance radius (rule 8), keep the Google Places result,
    display it on Google Maps, label its source as Google Places and
    state that it is a Google Places fallback. Never label Google data
    as a NAVER result, and never use AMap for South Korea.
5.  Mainland China: attempt AMap search only after Google has
    identified a `CN` result, and only if AMap search is permitted
    (section 7.4; currently it is not). If AMap search is unavailable,
    disabled, declined, fails or returns no result, keep the Google
    Places result, display it on Google Maps, label its source as
    Google Places and state that it is a Google Places fallback. Never
    label Google data as an AMap result.
6.  Search source and map provider are separate. `MapPlace.SearchSource`
    records which provider's search produced the data and is never
    changed; the map provider is chosen per result (a local map only
    for that provider's own results). The UI must show both and must
    not imply that a provider performed a search it did not perform.
7.  Results from several countries: local search follows the top
    result's country and the countries are reported. There is no
    selection UX yet.
8.  NAVER API HUB Search Local (implemented Stage 16B, PROTOTYPE):
    `GET https://naverapihub.apigw.ntruss.com/search/v1/local` with
    `query`, `display` (1–5; the app uses 5), `start=1`, `sort=random`,
    `format=json`, and the headers `X-NCP-APIGW-API-KEY-ID` (Client ID)
    and `X-NCP-APIGW-API-KEY` (Client Secret) of an NCP API HUB
    application. These credentials are separate from the NAVER Maps SDK
    client ID. Titles are stripped of HTML markup; the road address is
    preferred, with the lot-number address as fallback. NAVER returns no
    place ID, rating or telephone; none is fabricated. Relevance: NAVER
    results are kept only within 3 km of Google's top result and are
    ordered by distance (the Google result is context only; its data is
    never copied into a NAVER result). After an HTTP 401 the service is
    not called again in that app session. The Client Secret is embedded
    in the app only in opt-in builds (section 8.2); production must move
    this request behind a backend, which has not been designed or
    approved.
9.  Coordinates: do not assume an unverified provider coordinate format
    or datum.
    -   Google Places results with structured country `CN` (mainland
        China) are labelled GCJ-02 by `GooglePlacesCoordinatePolicy`
        (owner-approved application policy, Task A). The coordinate is
        kept exactly as returned; only the `CoordinateSystem` label is
        set. This is TripTrace's policy, based on Stage 4B visual tests
        and the LG V40 G1/G2 device test; Google does not document a
        GCJ-02 datum for Places, and it has not been verified against
        independent ground truth. Google Places results for every other
        country, including Hong Kong (`HK`), Macau (`MO`) and Taiwan
        (`TW`), and results without a country, are WGS-84.
    -   Google Maps layers (`IGoogleMapPlacementService`): a GCJ-02 place
        is pinned at its original coordinate on Road (default) and
        Hybrid, and at its GCJ-02 → WGS-84 conversion on Satellite. Any
        other place uses its own coordinate on every layer and is never
        converted. If the conversion is refused (near or outside the
        coverage region), Satellite shows no pin and a notice.
    -   AMap map: GCJ-02 places (including mainland-China Google Places
        results) are shown at their original coordinate, without
        conversion. The WGS-84 → GCJ-02 approximate-pin path remains
        only for WGS-84 places and is labelled approximate.
    -   NAVER Search Local `mapx` is longitude and `mapy` is latitude,
        each a string of digits equal to WGS-84 degrees × 10^7
        (documented as WGS-84; the scale was verified against
        independent landmark coordinates and NAVER map labels); values
        in any other form, or outside South Korea, are rejected. NAVER
        results are never converted (no GCJ-02).
    -   AMap results (future AMap Search API, currently disabled) are
        tagged GCJ-02 and follow the same Google layer rules.
    -   Convert only for display, only with the existing conversion
        service, and never modify the source result. Do not change the
        conversion algorithm or the coverage boundaries.

### 7.4 AMap Map-Rendering-Only Restriction (Standing Instruction)

Until the user explicitly confirms that AMap's sales team has replied
and authorises additional capabilities, AMap is used for map display
only.

Allowed: AMap SDK initialisation needed for display (including the
privacy-compliance calls), map view creation and lifecycle, tiles,
roads and labels, camera position and zoom, and pins with appropriately
prepared coordinates.

Not allowed: AMap POI search, geocoding or reverse geocoding, routing or
navigation, location services, AMap Web Services, and any other AMap
service beyond map rendering.

-   The restriction is enforced in the invocation path, not only in the
    UI: `AMapCapabilities.PoiSearchEnabled` is `false`, and both
    `RoutedDestinationSearchService` and
    `AMapDestinationSearchService.SearchAsync` refuse before any
    consent prompt or SDK call.
-   Keep the dormant AMap POI search implementation. Do not delete it,
    and do not reactivate or test it without the user's explicit
    authorisation.
-   The AMap privacy consent flow must not be bypassed. (Observed in
    Stage 15: the AMap map native library is loaded into the process at
    app start-up, before consent, alongside the NAVER library; AMap's
    own SDK activity starts only after consent. Not yet investigated.)
-   Do not alter this restriction without the user's explicit approval.
-   Release packaging: the AMap JAR ships its native libraries and
    assets only as Java resources, which .NET for Android does not
    package reliably. `TravelApp.AMap.Android` extracts the ARM64 map
    library and the 213 SDK assets from the pinned JAR, and
    `TravelApp.csproj` declares them (`AndroidNativeLibrary`,
    `AndroidAsset`), excludes `libapssdk.so` and armeabi-v7a, and fails
    the Release build (`MERBYTEAMAP001`/`002`) if they are missing.
    Details and limitations: `docs/map-provider-architecture.md`.

## 8. Security, API Keys, and Configuration

-   Never hard-code API keys, access tokens, passwords, connection
    strings containing secrets, or other credentials in source code.
-   Never commit real secrets to Git.
-   Do not place real secrets in `.cs`, `.xaml`, `.csproj`, manifests,
    comments, or committed configuration files.
-   Never place real API keys, passwords, signing credentials, or
    keystores in tracked files or in documentation, including this file.
-   Keys embedded in the app (manifest meta-data, Info.plist) can be
    extracted from the installed package and are not secret. Restrict
    them with the provider's application restrictions where these
    exist. Where none exist (for example the AMap Web Services key),
    treat the key as prototype-only (section 13.2).
-   Do not expose upstream AI provider credentials in the TravelApp
    application.
-   OmniRoute is part of the development/agent environment. Do not
    assume OmniRoute is an application runtime dependency unless an
    explicit application feature requires it.
-   The configuration and credential mechanism for Google Maps, AMap,
    Naver Maps, and future backend services is not yet finalized, except
    for the Android live-search key reuse recorded in section 13.1, the
    Android AMap prototype credentials recorded in section 13.2 and the
    NAVER API HUB prototype credentials recorded in section 8.2.
-   Do not invent a secrets/configuration mechanism without human
    approval.
-   When implementing credentials, consider platform/provider
    restrictions and the security model of the relevant API rather than
    blindly treating every client-side map key as a server secret.
-   If a feature requires a new credential, explain where it must live,
    how it is protected, and what restrictions should be applied before
    implementation.

### 8.1 Android Release Signing (Approved)

Debug and Release use separate signing identities. Certificate
fingerprints are public identifiers, not secrets.

-   Debug: the default Android debug keystore. Certificate
    `CN=Android Debug, O=Android, C=US`, SHA-1
    `73:9B:E6:21:B4:66:28:67:19:82:6D:6F:1B:ED:C9:0B:33:AF:18:A1`,
    SHA-256
    `0deaccf34b6170404a70a3f502cb308ae64e2a6a5d53b091f381abd322085b46`.
-   Release: the Merbyte release certificate, alias `travelapp`, in the
    PKCS12 keystore `%USERPROFILE%\MerbyteKeys\TravelApp.keystore`
    (outside the repository). Certificate
    `CN=Merbyte TravelApp, OU=Development, O=Merbyte, L=Singapore,
    ST=Singapore, C=SG`, SHA-1
    `CE:04:DE:56:C0:91:61:4A:5F:C5:1D:83:03:D4:35:76:80:62:41:AD`,
    SHA-256
    `5E:DB:1E:05:05:1F:F4:2E:9E:DF:6C:E6:C2:80:AE:46:A4:6D:7B:4B:BA:B2:D5:AF:67:9C:DA:67:C1:44:5C:55`.

Configuration:

-   `AndroidSigning.Local.props` at the repository root (Git-ignored,
    machine-local) is imported by `TravelApp.csproj`. For Android Release
    builds only, it sets `AndroidKeyStore=true`,
    `AndroidSigningKeyStore=$(USERPROFILE)\MerbyteKeys\TravelApp.keystore`,
    `AndroidSigningKeyAlias=travelapp`,
    `AndroidSigningStorePass=env:MERBYTE_ANDROID_STORE_PASS` and
    `AndroidSigningKeyPass=env:MERBYTE_ANDROID_KEY_PASS`. It contains no
    passwords.
-   Passwords are supplied only through the user-scoped environment
    variables `MERBYTE_ANDROID_STORE_PASS` and `MERBYTE_ANDROID_KEY_PASS`.
    They are independent; set both, even if the values are the same.
    Restart Visual Studio or the terminal after setting them.
-   Never write a literal password into any file, command line, log,
    document or agent conversation. Never create a password file.
-   `env:` indirection is not supported for AAB packaging. Android
    Release must stay APK-only (`AndroidPackageFormats=apk`) unless this
    signing approach is revised and approved.

Fail-closed guard: the `MerbyteValidateReleaseSigning` target in
`TravelApp.csproj` runs before `BeforeBuild` and `SignAndroidPackage` for
Android Release builds (not design-time builds). It fails the build when
`AndroidKeyStore` is not `true`; the keystore path is empty, missing, or
not the expected `MerbyteReleaseKeyStore`; the alias is empty or not
`travelapp`; either password property is not the exact `env:` reference;
AAB packaging is enabled; or either password environment variable is unset
or empty. It checks only whether the variables are set and never reads
their values into MSBuild properties or logs. Debug, iOS, Mac Catalyst and
Windows builds are not affected. Moving the keystore requires an approved
change to `MerbyteReleaseKeyStore` in `TravelApp.csproj`.

Validation: after any signed build, inspect the actual APK with
`scripts\Verify-AndroidApkSigning.ps1` (read-only; no secrets):

``` powershell
.\scripts\Verify-AndroidApkSigning.ps1 -Configuration Release -ApkPath <path to -Signed.apk>
.\scripts\Verify-AndroidApkSigning.ps1 -Configuration Debug -ApkPath <path to -Signed.apk>
```

It fails if verification fails, if there is not exactly one signer, if
the fingerprints differ from those above, if a Release APK is signed with
the Android debug certificate or is debuggable, or if the package name is
not `com.merbyte.travelapp`.

Agents must not build, sign, publish or install Release packages, or
change the keystore, alias, fingerprints or guard, without explicit human
approval.

#### Default APK Build and Signing Policy (Standing Instruction)

Until the user explicitly changes this policy, every APK an agent builds
for TravelApp must use the Release configuration and the approved Merbyte
Release signing identity described above:

1.  Build with `Configuration=Release`, not Debug.
1a. Always pass the NAVER API HUB prototype opt-in explicitly
    (`-p:MerbyteNaverApiHubPrototype=true`) when building a signed
    Android Release APK, whether or not the task concerns NAVER (owner
    instruction, Task A3; omitting it produced an APK without NAVER
    Local Search). Confirm `MERBYTENAVER002` appears in the build output
    and that both NAVER manifest values are present and non-empty,
    without printing them. Never silently omit the flag. Such APKs
    contain the NAVER Client Secret and must not be distributed
    (section 8.2).
2.  Sign only with the approved configuration above: keystore
    `%USERPROFILE%\MerbyteKeys\TravelApp.keystore`, alias `travelapp`,
    passwords from `MERBYTE_ANDROID_STORE_PASS` and
    `MERBYTE_ANDROID_KEY_PASS`.
3.  Never fall back to the Android debug certificate for a Release APK.
4.  After a successful build, run
    `.\scripts\Verify-AndroidApkSigning.ps1 -Configuration Release -ApkPath "<path-to-Signed.apk>"`.
5.  Confirm the APK has the approved Merbyte Release SHA-1
    `CE:04:DE:56:C0:91:61:4A:5F:C5:1D:83:03:D4:35:76:80:62:41:AD`.
6.  If the signing configuration is missing, signing fails, or
    verification fails, stop and report the issue. Do not deliver an
    incorrectly signed APK.
7.  Never expose, request, print or store signing passwords in source
    files, logs, prompts or reports.

Approval boundary: this policy defines how an APK is built once an APK
build has been authorised. It does not grant permission to build, sign,
install, publish, distribute, commit or push. Existing stage-specific
approval requirements remain unchanged.

### 8.2 NAVER API HUB Prototype Credentials (Stage 16B)

-   Prototype credentials live in `GoogleMaps.Local.props` (repository
    root, Git-ignored, never committed): `GoogleMapsAndroidApiKey`,
    `NaverMapsAndroidClientId` (NAVER Maps SDK, map rendering),
    `NaverApiHubClientId` and `NaverApiHubClientSecret` (NAVER API HUB
    Search Local), `AMapAndroidApiKey` and `AMapWebServiceApiKey`. The
    NAVER Maps SDK client ID and the NAVER API HUB credentials are
    different products; never use one in place of the other.
-   Opt-in: the NAVER API HUB values are embedded in the Android manifest
    (`com.merbyte.travelapp.NAVER_API_HUB_CLIENT_ID` and
    `..._CLIENT_SECRET`, read by `NaverApiHubCredentialProvider`) only
    when the build passes `-p:MerbyteNaverApiHubPrototype=true`. Without
    it the values are empty and South Korea searches use the Google
    Places fallback. With it the build fails (`MERBYTENAVER001`) if
    either value is missing and warns (`MERBYTENAVER002`) that the APK
    contains the Client Secret.
-   An opted-in APK contains the NAVER API HUB Client Secret, which can
    be extracted. Such APKs are controlled prototype artifacts (for
    example the founder-distribution APKs in the Git-ignored
    `artifacts/founder-distribution/`), not production-safe: never
    upload them publicly. Build outputs in `bin/` and `obj/` of an
    opted-in build also contain the secret. Rotate the secret in the NCP
    console if an APK spreads beyond its intended recipients.
-   Never print, log or report credential values. Verify packaged
    credentials only by comparing them in memory and reporting
    present/matches.
-   Build or distribute an opted-in APK only when the user explicitly
    authorises it. Once a signed Android Release APK build is
    authorised, the opt-in is mandatory (section 8.1, step 1a); never
    distribute, upload or share the resulting APK.

## 9. NuGet and External Dependencies

Do not add, remove, or replace NuGet packages without human approval.

When proposing a package, provide:

1.  package name
2.  exact version
3.  purpose
4.  why the existing framework/project cannot reasonably provide the
    functionality
5.  important compatibility or licensing considerations where relevant

Rules:

-   Avoid floating package versions.
-   Keep MAUI framework package versions aligned with the installed MAUI
    workload and existing project configuration.
-   Prefer current, maintained .NET/MAUI-compatible packages.
-   Avoid obsolete Xamarin-era packages unless a specific compatibility
    requirement has been reviewed.
-   Do not add duplicate or overlapping libraries without a clear
    reason.
-   Do not add map-provider packages until the map architecture is
    approved.
-   Do not add an MVVM toolkit until that decision is approved.

After an approved `.csproj` dependency change, restore and build the
affected target.

## 10. File Modification Rules for AI Agents

AI agents may modify files only when the current task explicitly
authorizes implementation.

Before making architectural changes, identify the affected files and
explain important assumptions.

Do not modify these generated/build/runtime folders directly:

``` text
.git/
.vs/
bin/
obj/
```

Do not edit generated files to fix problems. Fix the
source/configuration that generates them.

Do not casually rename or delete existing project folders, platform
files, or resource folders.

When adding a View:

-   add both the `.xaml` and `.xaml.cs` files
-   use a consistent `x:Class` and namespace
-   keep code-behind thin
-   use normal MAUI XAML build behavior
-   do not add unnecessary project-file overrides

When modifying an existing file:

-   make the smallest reasonable change
-   preserve unrelated code
-   do not reformat an entire file unless requested
-   do not silently refactor unrelated architecture
-   explain significant changes in the final response

Never modify `.gitignore` merely to make a build or generated file
disappear. If an ignore rule genuinely needs to change, explain why and
obtain approval when the change affects repository behavior.

## 11. Build, Validation, and Testing

Visual Studio 2026 is the primary build and debugging environment.

After non-trivial implementation changes:

-   build the affected target
-   fix compilation and XAML source-generation errors
-   report warnings that may affect correctness
-   verify Android and iOS for user-facing features where practical

CLI builds may be used for validation, for example:

``` powershell
dotnet build TravelApp\TravelApp.csproj
```

Do not treat a successful compile as proof that a platform-specific
feature works correctly.

There is currently no test project or selected test framework.

-   Do not create a test project or select xUnit/NUnit/MSTest without
    human approval.
-   When testing infrastructure is approved, update this document with
    the agreed testing conventions.

## 12. Working Style for Cline and Other AI Agents

1.  Inspect before editing.
2.  Make focused, minimal changes.
3.  Preserve existing working code unless the task requires changing it.
4.  Do not make architectural decisions silently.
5.  Ask before adding packages or committing to deferred architecture.
6.  Prefer simple, maintainable implementations over unnecessary
    abstraction.
7.  Keep provider-specific concerns behind clear boundaries.
8.  Build after meaningful changes.
9.  Report what changed, what was verified, and any remaining issues.
10. If the requested change conflicts with this document, stop and
    explain the conflict rather than silently overriding the rule.

For ambiguous tasks, first provide a proposed approach and affected
files before making broad changes.

## 13. Deferred Architectural Decisions

The following decisions are intentionally open and must not be assumed:

-   concrete Google Maps / AMap / Naver Maps architecture
-   map SDK/control and native-binding strategy
-   exact map abstraction/interface shape
-   runtime/build-time provider-selection strategy (the country policy
    and the routing and fallback rules are recorded in sections 13.1
    and 7.3)
-   MVVM toolkit versus framework `INotifyPropertyChanged`
    implementation
-   HTTP/REST client strategy beyond the current per-service
    `HttpClient` (see section 13.1)
-   secrets and configuration-loading mechanism, other than the Android
    live-search key reuse in section 13.1, the Android AMap prototype
    credentials in section 13.2 and the Android Release signing
    configuration in section 8.1
-   release logging strategy
-   test framework and test project
-   CI/CD pipeline
-   centralized package/version management
-   localization strategy
-   application-wide state-management architecture
-   authentication architecture, if/when required
-   backend/API architecture, if/when required (AMap Web Services calls
    and NAVER API HUB Search Local must move behind a backend before
    production; see sections 13.2 and 8.2)

When one of these decisions becomes necessary, stop before implementing
the irreversible part and present the options and recommendation to the
human.

### 13.1 Decisions Finalized in Step 13.7

The following decisions were approved and implemented in Step 13.7
(live map search). They apply to the live destination search feature
and do not settle the other open items above.

-   Live destination search uses Google Places API (New) Text Search
    (`places:searchText`), implemented by
    `GooglePlacesDestinationSearchService` behind the provider-agnostic
    `IDestinationSearchService`.
-   HTTP client: each service currently owns its own `HttpClient`
    instance. This records the existing implementation, not a
    project-wide HTTP-client architecture.
-   Credentials: Android live search reuses the existing
    `com.google.android.geo.API_KEY` manifest meta-data entry, read
    through `IGoogleApiCredentialProvider`. Its value comes from
    `GoogleMaps.Local.props`, which must remain local, ignored, and
    untracked. Never write the key into source, documentation, or logs.
-   Provider selection (`MapProviderResolver`): mainland China (`CN`) →
    AMap identity; South Korea (`KR`) → NAVER Maps; all other locations
    → Google Maps.
-   China fallback: AMap rendering is not implemented in `MapHostView`.
    The live-search page preserves the AMap identity, shows a pinned
    Google fallback map, and displays the status
    `Provider not supported by MapHostView`. (Superseded: AMap map
    rendering now exists, and the China and South Korea fallback rules
    are in section 7.3.)
-   Current limitations: live-search credential retrieval is
    Android-only. iOS live search and NAVER iOS rendering are not
    implemented.
-   Validation: the Step 13.7 Android build succeeded and all six
    Step 13.7 Android device acceptance tests passed. iOS was not built
    or tested for Step 13.7.

### 13.2 Implemented After Step 13.7

The following work was approved, implemented, and pushed to `main`
(`49279d3`, `2393291`). It records the current implementation and does
not settle the open items above.

Coordinate conversion (`49279d3`):

-   `CoordinateSystem` (`Wgs84`, `Gcj02`) identifies the coordinate
    system of `MapPlace.Location`. `MapPlace.CoordinateSystem` defaults
    to `Wgs84`; code that produces GCJ-02 coordinates must set `Gcj02`
    explicitly. `MapPlace.WithLocation(...)` returns a shallow copy with
    a new location and coordinate system.
-   `ICoordinateConversionService` / `CoordinateConversionService`:
    offline, synchronous, provider-agnostic conversion
    (`ConvertWgs84ToGcj02`, `ConvertGcj02ToWgs84`), returning a
    `CoordinateConversionResult`. The input place is never modified.
-   Algorithm: WGS-84 to GCJ-02 uses the widely published
    reconstruction of the GCJ-02 transformation (Krasovsky 1940
    constants); GCJ-02 to WGS-84 inverts it by fixed-point iteration.
    The official algorithm is unpublished. This implementation is not
    certified or geodetically authoritative. `ResidualMetres` measures
    numerical convergence only, not accuracy.
-   `CoordinateConversionOptions.Default`: 0.1 m tolerance, at most 20
    iterations.
-   Results report a `CoordinateConversionStatus`: `Success`,
    `InvalidCoordinate`, `CoordinateSystemMismatch`, `OutsideCoverage`,
    `NearCoverageBoundary`, or `NotConverged`. These expected outcomes
    are reported, not thrown. A null place, invalid options, and
    cancellation throw.
-   Coverage: `IGcj02CoverageRegion` / `RectangleGcj02CoverageRegion`
    approximates mainland China with inclusion and exclusion rectangles
    (Hong Kong, Macau, Taiwan, Penghu, Kinmen, and Matsu are excluded)
    and classifies WGS-84 positions as `Covered`, `NearBoundary`, or
    `Outside`. Positions near the boundary are not converted. Known
    limitations: border edges are coarse; small offshore islands may be
    misclassified (Pratas Island is classified `Covered`); Macau New
    Urban Zone A is classified `NearBoundary`.
-   China test dataset: `IChinaTestLocationDataset` /
    `ChinaTestLocationDataset` lists 15 mainland-China attractions.
    PLACEHOLDER DATA: only names and city are populated. Address,
    GCJ-02 location, WGS-84 reference, and reference source are null,
    and every entry is `PendingVerification`. The `AMap` provider value
    records the intended association, not a verified coordinate source.
-   Not yet done: DI registration in `MauiProgram.cs`, a conversion page
    or Shell route, automated tests, and validation against independent
    reference coordinates. No test project exists and no tests have been
    run; test execution on the current development machine is blocked
    by Windows Smart App Control. The code compiles in the Android build
    but has not been executed on a device.

AMap Overseas prototype credentials, Android only (`2393291`):

-   `GoogleMaps.Local.props` (local, Git-ignored, never committed)
    supplies `AMapAndroidApiKey` and `AMapWebServiceApiKey`.
    `TravelApp.csproj` passes them to the Android manifest through
    `AndroidManifestPlaceholders`.
-   Android SDK credential: manifest meta-data
    `com.amap.api.v2.apikey`, for the AMap Android SDK to read once it
    is integrated. No code reads it, and no AMap SDK is present. The key
    is restricted in the AMap console to the package name
    `com.merbyte.travelapp` and the registered signing certificates.
-   Web Services credential: manifest meta-data
    `com.merbyte.travelapp.AMAP_WEB_SERVICE_API_KEY`, read through
    `IAMapWebServiceCredentialProvider` (shared
    `AMapWebServiceCredentialProvider` in `Services/`, Android part in
    `Platforms/Android/Services/`), registered as a singleton in
    `MauiProgram.cs`. A missing, empty, or unsubstituted value is
    reported as not configured. The key is never logged or included in
    exception messages. No service uses it yet.
-   The two credentials are separate: different properties,
    placeholders, and meta-data names. Never use one in place of the
    other.
-   PROTOTYPE ONLY. The Web Services key embedded in the APK can be
    extracted and is not a secret, and AMap Web Services keys cannot be
    restricted to this app. Production must move AMap Web Services calls
    behind a backend service, preserving the existing map-provider and
    service abstractions. Do not obfuscate the key as a substitute.
-   Not implemented: iOS AMap credentials, the AMap SDK, AMap REST
    endpoints, and backend services.
-   Validation: the Android Debug build succeeded, and the generated
    manifest contains both meta-data entries with substituted values.
    Nothing has been run on a device. iOS was not built.

Status update after Stages 13–16B (the records above are kept as
written):

-   Coordinate conversion is now registered in `MauiProgram.cs` and used
    for map display preparation (section 7.3, rule 9). It has still not
    been validated against independent reference coordinates, and no
    conversion page or tests exist.
-   The AMap Android SDK is now present (`TravelApp.AMap.Android`) and
    reads `com.amap.api.v2.apikey` for map rendering only (section
    7.4). AMap POI search exists but is disabled. The AMap Web Services
    key is still unused.
-   Stage 16B: NAVER API HUB Search Local is implemented for South Korea
    (sections 7.3 and 8.2).

## 14. Current Baseline

At the time this document was created (commit `f5f3a05`):

-   the project is a .NET 10 MAUI template-based application
-   Android and iOS are the primary targets
-   `Models/`, `Services/`, `ViewModels/`, and `Views/` are established
    folders
-   no application services are registered in `MauiProgram.cs`
-   no MVVM toolkit has been selected
-   no map SDK/provider package has been selected
-   no test project exists
-   no application-specific secrets/configuration mechanism has been
    selected

Treat this baseline as the starting point. Update this document when an
architectural decision is deliberately made and approved. Decisions
recorded in section 13.1 supersede the corresponding baseline items.

The historical list above is kept unchanged. The following items no
longer describe the repository:

-   "no application services are registered in `MauiProgram.cs`":
    map abstraction, place search, and live destination search
    services, ViewModels, and pages are now registered there. This is
    a factual update, not an architectural decision.
-   "no map SDK/provider package has been selected": Google Maps SDKs
    (Android and iOS) and a NAVER Maps Android binding are present in
    the repository without an explicit approval record (see section
    7.1). Google Places Text Search for live search is a recorded
    decision (section 13.1). No AMap or NAVER iOS SDK has been
    selected. (Update: an AMap Android binding is now present and used
    for map rendering only; see sections 7.1 and 7.4. No NAVER iOS SDK
    has been selected.)
-   "no application-specific secrets/configuration mechanism has been
    selected": partially superseded. The Android live-search key
    reuse through `GoogleMaps.Local.props` is recorded in section
    13.1. No general mechanism has been selected.
