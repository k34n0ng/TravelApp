namespace TravelApp.Services;

/// <summary>
/// Whether the AMap map renderer and AMap POI search can be used in this process. Keeps platform
/// and architecture checks out of shared ViewModels. Rendering and search are reported separately:
/// the AMap native (SO) libraries are needed by the 3D map only, while POI search uses the search
/// JAR (AMap Overseas Android SDK guide, "Set Up in Android Studio" and "Place Search").
/// </summary>
public interface IAMapAvailability
{
    /// <summary>
    /// True when AMap POI search can run in this process: Android with the AMap Android SDK key
    /// configured. Does not depend on the map native libraries or the process architecture.
    /// Independent of consent, which callers must still obtain before searching.
    /// </summary>
    bool IsSearchSupported { get; }

    /// <summary>
    /// True when this platform/process can run AMap: Android, ARM64 process with the AMap
    /// native libraries installed, and the AMap Android SDK key configured. Independent of consent.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>True when <see cref="IsSupported"/> and the user has accepted AMap.</summary>
    bool IsAvailable { get; }
}
