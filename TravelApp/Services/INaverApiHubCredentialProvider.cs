namespace TravelApp.Services;

/// <summary>
/// Supplies the NAVER API HUB application credentials (Client ID and Client Secret) used by
/// NAVER Local Search. Separate from the NAVER Maps SDK client ID used for map rendering.
/// </summary>
/// <remarks>
/// PROTOTYPE ONLY. The Android implementation reads values embedded in the manifest, and they are
/// embedded only when a build explicitly opts in (MerbyteNaverApiHubPrototype=true; see
/// TravelApp.csproj). An APK built that way contains the Client Secret, which can be extracted:
/// it must never be distributed. Production must move NAVER Local Search behind a backend; replace
/// this provider rather than obfuscating the secret. Implementations must never log or expose
/// either value.
/// </remarks>
public interface INaverApiHubCredentialProvider
{
    /// <summary>True when both a Client ID and a Client Secret are configured.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// The configured credentials, or null when either is missing, empty or an unsubstituted
    /// placeholder.
    /// </summary>
    NaverApiHubCredentials? GetCredentials();
}

/// <summary>NAVER API HUB credentials. Never log, display or include in exception messages.</summary>
public sealed class NaverApiHubCredentials
{
    public NaverApiHubCredentials(string clientId, string clientSecret)
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
    }

    public string ClientId { get; }

    public string ClientSecret { get; }

    // Never expose the values through ToString (for example in debugger output or logs).
    public override string ToString() => nameof(NaverApiHubCredentials);
}
