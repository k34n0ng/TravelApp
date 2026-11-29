namespace TravelApp.Services;

/// <summary>
/// Reads the NAVER API HUB credentials from platform configuration (PROTOTYPE ONLY; see
/// <see cref="INaverApiHubCredentialProvider"/>). Platform parts live under Platforms/;
/// platforms without an implementation report no credentials.
/// </summary>
public sealed partial class NaverApiHubCredentialProvider : INaverApiHubCredentialProvider
{
    private readonly Lazy<NaverApiHubCredentials?> _credentials;

    public NaverApiHubCredentialProvider()
    {
        _credentials = new Lazy<NaverApiHubCredentials?>(() =>
        {
            string? clientId = null;
            string? clientSecret = null;
            ReadPlatformCredentials(ref clientId, ref clientSecret);

            clientId = Normalize(clientId);
            clientSecret = Normalize(clientSecret);

            return clientId == null || clientSecret == null
                ? null
                : new NaverApiHubCredentials(clientId, clientSecret);
        });
    }

    public bool IsConfigured => _credentials.Value != null;

    public NaverApiHubCredentials? GetCredentials() => _credentials.Value;

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();

        // An unsubstituted manifest placeholder is not a credential.
        return value.StartsWith("${", StringComparison.Ordinal) ? null : value;
    }

    partial void ReadPlatformCredentials(ref string? clientId, ref string? clientSecret);
}
