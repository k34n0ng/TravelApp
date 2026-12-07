using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// TEMPORARY (AMap full-capability test branch): shared part of <see cref="IAMapFeatureTestService"/>.
/// Checks the capability switch, platform support and AMap privacy consent; the Android part under
/// Platforms/Android/Services/ calls the AMap search SDK. Other platforms report every test as not run.
/// </summary>
public sealed partial class AMapFeatureTestService : IAMapFeatureTestService
{
    private readonly IAMapAvailability _availability;
    private readonly IMapPrivacyConsentService _consent;

    public AMapFeatureTestService(IAMapAvailability availability, IMapPrivacyConsentService consent)
    {
        _availability = availability;
        _consent = consent;
    }

    public async Task<IReadOnlyList<AMapFeatureTestResult>> RunAllAsync(
        IProgress<AMapFeatureTestResult>? progress,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!AMapCapabilities.FullCapabilityTestEnabled)
        {
            return Single("AMap feature tests are switched off (AMapCapabilities.FullCapabilityTestEnabled).", progress);
        }

        if (!_availability.IsSearchSupported)
        {
            return Single("AMap search SDK is not available: it needs Android and a configured AMap key.", progress);
        }

        if (!await _consent.RequestAMapConsentAsync(askAgainIfDeclined: true))
        {
            return Single("AMap permission was declined in the AMap privacy prompt; no AMap call was made.", progress);
        }

        Task<IReadOnlyList<AMapFeatureTestResult>>? run = null;
        RunPlatform(progress, cancellationToken, ref run);
        if (run == null)
        {
            return Single("AMap feature tests run on Android only.", progress);
        }

        return await run;
    }

    partial void RunPlatform(
        IProgress<AMapFeatureTestResult>? progress,
        CancellationToken cancellationToken,
        ref Task<IReadOnlyList<AMapFeatureTestResult>>? run);

    private static IReadOnlyList<AMapFeatureTestResult> Single(string reason, IProgress<AMapFeatureTestResult>? progress)
    {
        var result = new AMapFeatureTestResult
        {
            Feature = "All AMap feature tests",
            Outcome = AMapFeatureTestOutcome.NotRun,
            Detail = reason
        };
        progress?.Report(result);
        return new[] { result };
    }
}
