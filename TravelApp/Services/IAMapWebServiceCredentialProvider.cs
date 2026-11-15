namespace TravelApp.Services;

/// <summary>
/// Supplies the AMap Web Services (REST) API key. Separate from the AMap Android SDK key,
/// which the AMap SDK reads itself from the com.amap.api.v2.apikey manifest meta-data.
/// </summary>
/// <remarks>
/// PROTOTYPE ONLY. The current implementation reads a key embedded in the Android manifest
/// (populated from GoogleMaps.Local.props). A key distributed in the APK can be extracted, and
/// AMap Web Services keys cannot be restricted to this app. Production must obtain Web Services
/// access through a backend; replace this provider rather than obfuscating the key.
/// Implementations must never log or expose the key.
/// </remarks>
public interface IAMapWebServiceCredentialProvider
{
    /// <summary>True when a non-empty key is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>The configured key, or null when it is missing or empty.</summary>
    string? GetApiKey();

    /// <summary>The configured key.</summary>
    /// <exception cref="InvalidOperationException">
    /// No key is configured. The message never contains a key value.
    /// </exception>
    string GetRequiredApiKey();
}
