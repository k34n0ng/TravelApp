using System.Diagnostics;
using Android.Content.PM;

namespace TravelApp.Services;

/// <summary>
/// Android part: reads the AMap Web Services key from the application-specific
/// com.merbyte.travelapp.AMAP_WEB_SERVICE_API_KEY manifest meta-data (populated from
/// GoogleMaps.Local.props). Deliberately separate from the AMap SDK's com.amap.api.v2.apikey.
/// </summary>
public sealed partial class AMapWebServiceCredentialProvider
{
    private const string ApiKeyMetaDataName = "com.merbyte.travelapp.AMAP_WEB_SERVICE_API_KEY";

    partial void ReadPlatformApiKey(ref string? apiKey)
    {
        try
        {
            var context = global::Android.App.Application.Context;
            var applicationInfo = context.PackageManager?.GetApplicationInfo(
                context.PackageName!,
                PackageInfoFlags.MetaData);

            apiKey = applicationInfo?.MetaData?.GetString(ApiKeyMetaDataName);
        }
        catch (Exception ex)
        {
            // Exception type only; never the key or the meta-data contents.
            Debug.WriteLine($"AMapWebServiceCredentialProvider: failed to read API key meta-data ({ex.GetType().Name}).");
        }
    }
}
