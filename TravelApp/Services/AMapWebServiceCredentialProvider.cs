namespace TravelApp.Services;

/// <summary>
/// Reads the AMap Web Services API key from platform configuration (PROTOTYPE ONLY; see
/// <see cref="IAMapWebServiceCredentialProvider"/>). Platform parts live under Platforms/;
/// platforms without an implementation report no key.
/// </summary>
public sealed partial class AMapWebServiceCredentialProvider : IAMapWebServiceCredentialProvider
{
    private const string NotConfiguredMessage =
        "AMap Web Services API key is not configured. Set AMapWebServiceApiKey in GoogleMaps.Local.props.";

    private readonly Lazy<string?> _apiKey;

    public AMapWebServiceCredentialProvider()
    {
        _apiKey = new Lazy<string?>(() =>
        {
            string? apiKey = null;
            ReadPlatformApiKey(ref apiKey);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            apiKey = apiKey.Trim();

            // An unsubstituted manifest placeholder is not a key.
            return apiKey.StartsWith("${", StringComparison.Ordinal) ? null : apiKey;
        });
    }

    public bool IsConfigured => _apiKey.Value != null;

    public string? GetApiKey() => _apiKey.Value;

    public string GetRequiredApiKey() =>
        _apiKey.Value ?? throw new InvalidOperationException(NotConfiguredMessage);

    partial void ReadPlatformApiKey(ref string? apiKey);
}
