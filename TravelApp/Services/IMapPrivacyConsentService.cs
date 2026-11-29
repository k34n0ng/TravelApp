namespace TravelApp.Services;

/// <summary>
/// Records the user's privacy consent for map SDKs that require it before initialisation.
/// Currently only AMap (mainland China) requires consent; Google Maps and NAVER Maps are unaffected.
/// </summary>
/// <remarks>
/// TEMPORARY FOUNDER-DEMO CONSENT. The disclosure wording is not the final Merbyte privacy
/// policy and has not been legally approved.
/// </remarks>
public interface IMapPrivacyConsentService
{
    /// <summary>True when the user has explicitly accepted AMap.</summary>
    bool HasAMapConsent { get; }

    /// <summary>True when the user has accepted or declined AMap.</summary>
    bool HasAMapDecision { get; }

    /// <summary>
    /// Returns the stored decision, or asks the user and stores the answer. A stored decline is
    /// asked again only when <paramref name="askAgainIfDeclined"/> is true (an explicit user action).
    /// Returns true only when AMap was accepted.
    /// </summary>
    Task<bool> RequestAMapConsentAsync(bool askAgainIfDeclined = false);
}
