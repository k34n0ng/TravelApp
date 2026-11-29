using System.Diagnostics;
using System.Runtime.InteropServices;
using Android.Content.PM;

namespace TravelApp.Services;

/// <summary>
/// Android part. Map rendering (CheckPlatformSupport): AMap is supported only in an ARM64 process whose installed native library
/// directory contains the AMap map library (the SDK ships ARM libraries only, so x86_64 builds
/// and emulators fall back to Google), and only when the AMap Android SDK key is configured.
/// POI search (CheckPlatformSearchSupport): only the AMap Android SDK key is required.
/// Nothing is loaded here; the key value is never logged.
/// </summary>
public sealed partial class AMapAvailability
{
    private const string AMapKeyMetaDataName = "com.amap.api.v2.apikey";
    private const string AMapMapLibraryPattern = "libAMapSDK_MAP_*.so";

    partial void CheckPlatformSupport(ref bool supported)
    {
        try
        {
            if (RuntimeInformation.ProcessArchitecture != Architecture.Arm64)
            {
                return;
            }

            var context = global::Android.App.Application.Context;
            var applicationInfo = context.PackageManager?.GetApplicationInfo(
                context.PackageName!,
                PackageInfoFlags.MetaData);

            var nativeLibraryDir = applicationInfo?.NativeLibraryDir;
            if (string.IsNullOrEmpty(nativeLibraryDir) ||
                !Directory.Exists(nativeLibraryDir) ||
                !Directory.EnumerateFiles(nativeLibraryDir, AMapMapLibraryPattern).Any())
            {
                return;
            }

            if (!IsKeyConfigured(applicationInfo))
            {
                return;
            }

            supported = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"AMapAvailability: support check failed ({ex.GetType().Name}).");
        }
    }

    /// <summary>
    /// POI search uses the AMap search JAR only (no SO library), so it needs just the AMap
    /// Android SDK key; it does not depend on the process architecture or the map library.
    /// </summary>
    partial void CheckPlatformSearchSupport(ref bool supported)
    {
        try
        {
            var context = global::Android.App.Application.Context;
            var applicationInfo = context.PackageManager?.GetApplicationInfo(
                context.PackageName!,
                PackageInfoFlags.MetaData);

            supported = IsKeyConfigured(applicationInfo);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"AMapAvailability: search support check failed ({ex.GetType().Name}).");
        }
    }

    // A missing, empty or unsubstituted (${...}) manifest value means not configured. Never logged.
    private static bool IsKeyConfigured(ApplicationInfo? applicationInfo)
    {
        var key = applicationInfo?.MetaData?.GetString(AMapKeyMetaDataName);
        return !string.IsNullOrWhiteSpace(key) &&
               !key.TrimStart().StartsWith("${", StringComparison.Ordinal);
    }
}
