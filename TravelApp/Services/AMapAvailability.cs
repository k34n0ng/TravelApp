namespace TravelApp.Services;

/// <summary>
/// Shared part of <see cref="IAMapAvailability"/>. Platform parts live under Platforms/;
/// platforms without an implementation (iOS, Mac Catalyst, Windows) report AMap as unsupported,
/// so Live Map Search keeps its Google fallback there.
/// </summary>
public sealed partial class AMapAvailability : IAMapAvailability
{
    private readonly IMapPrivacyConsentService _consent;
    private readonly Lazy<bool> _isSupported;
    private readonly Lazy<bool> _isSearchSupported;

    public AMapAvailability(IMapPrivacyConsentService consent)
    {
        _consent = consent;
        _isSupported = new Lazy<bool>(() =>
        {
            var supported = false;
            CheckPlatformSupport(ref supported);
            return supported;
        });
        _isSearchSupported = new Lazy<bool>(() =>
        {
            var supported = false;
            CheckPlatformSearchSupport(ref supported);
            return supported;
        });
    }

    public bool IsSearchSupported => _isSearchSupported.Value;

    public bool IsSupported => _isSupported.Value;

    public bool IsAvailable => IsSupported && _consent.HasAMapConsent;

    partial void CheckPlatformSupport(ref bool supported);

    partial void CheckPlatformSearchSupport(ref bool supported);
}
