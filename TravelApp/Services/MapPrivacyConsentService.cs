using System.Diagnostics;

namespace TravelApp.Services;

/// <summary>
/// Stores map-SDK privacy consent in MAUI <see cref="Preferences"/> and asks the user with a
/// one-time disclosure. TEMPORARY FOUNDER-DEMO wording; not the final privacy policy.
/// </summary>
public sealed class MapPrivacyConsentService : IMapPrivacyConsentService
{
    private const string AMapConsentKey = "map_privacy.amap.demo_v1";
    private const string Accepted = "accepted";
    private const string Declined = "declined";

    private const string Title = "AMap for mainland China";
    private const string Message =
        "Merbyte TravelApp uses AMap (高德地图, AutoNavi) to show maps of mainland China.\n\n" +
        "When you view a mainland-China destination, the AMap SDK will be initialised on this " +
        "device and may process device and network information under AMap's own privacy policy.\n\n" +
        "This is a temporary demonstration notice, not the final Merbyte privacy policy.\n\n" +
        "Allow AMap for mainland-China maps? If you decline, Google Maps is used instead.";
    private const string AcceptText = "Allow AMap";
    private const string DeclineText = "Use Google Maps";

    private readonly SemaphoreSlim _promptLock = new(1, 1);

    public bool HasAMapConsent => Read() == Accepted;

    public bool HasAMapDecision => Read() is Accepted or Declined;

    public async Task<bool> RequestAMapConsentAsync(bool askAgainIfDeclined = false)
    {
        if (HasAMapConsent || (HasAMapDecision && !askAgainIfDeclined))
        {
            return HasAMapConsent;
        }

        await _promptLock.WaitAsync();
        try
        {
            // Another caller may have answered while this one waited.
            if (HasAMapConsent || (HasAMapDecision && !askAgainIfDeclined))
            {
                return HasAMapConsent;
            }

            var accepted = await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var page = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (page == null)
                {
                    return (bool?)null;
                }

                return await page.DisplayAlertAsync(Title, Message, AcceptText, DeclineText);
            });

            if (accepted is null)
            {
                // No page to ask on: record nothing, treat as not consented for now.
                Debug.WriteLine("MapPrivacyConsentService: no page available to request AMap consent.");
                return false;
            }

            Preferences.Default.Set(AMapConsentKey, accepted.Value ? Accepted : Declined);
            return accepted.Value;
        }
        finally
        {
            _promptLock.Release();
        }
    }

    private static string? Read() => Preferences.Default.Get<string?>(AMapConsentKey, null);
}
