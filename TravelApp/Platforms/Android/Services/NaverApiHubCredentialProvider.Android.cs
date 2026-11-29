using System.Diagnostics;
using Android.Content.PM;

namespace TravelApp.Services;

/// <summary>
/// Android part: reads the NAVER API HUB credentials from the application-specific manifest
/// meta-data. The values are present only in builds that opt in with
/// MerbyteNaverApiHubPrototype=true (see TravelApp.csproj); otherwise they are empty and NAVER
/// Local Search reports "not configured".
/// </summary>
public sealed partial class NaverApiHubCredentialProvider
{
    private const string ClientIdMetaDataName = "com.merbyte.travelapp.NAVER_API_HUB_CLIENT_ID";
    private const string ClientSecretMetaDataName = "com.merbyte.travelapp.NAVER_API_HUB_CLIENT_SECRET";

    partial void ReadPlatformCredentials(ref string? clientId, ref string? clientSecret)
    {
        try
        {
            var context = global::Android.App.Application.Context;
            var metaData = context.PackageManager?.GetApplicationInfo(
                context.PackageName!,
                PackageInfoFlags.MetaData)?.MetaData;

            // GetString is null when Android parsed a value as another type (for example an
            // all-digit value as an integer); fall back to the value's string form.
#pragma warning disable CA1422 // Bundle.Get is deprecated on API 33+ but still works; used only as a fallback.
            clientId = metaData?.GetString(ClientIdMetaDataName) ?? metaData?.Get(ClientIdMetaDataName)?.ToString();
            clientSecret = metaData?.GetString(ClientSecretMetaDataName) ?? metaData?.Get(ClientSecretMetaDataName)?.ToString();
#pragma warning restore CA1422
        }
        catch (Exception ex)
        {
            // Exception type only; never the credentials or the meta-data contents.
            Debug.WriteLine($"NaverApiHubCredentialProvider: failed to read credential meta-data ({ex.GetType().Name}).");
        }
    }
}
