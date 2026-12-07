using TravelApp.Models;

namespace TravelApp.Services;

/// <summary>
/// TEMPORARY (AMap full-capability test branch): runs each AMap search SDK feature once with fixed
/// mainland-China test inputs and reports whether it works or whether AMap refuses it.
/// </summary>
public interface IAMapFeatureTestService
{
    /// <summary>
    /// Runs every feature test in order, reporting each result as it completes. Asks for AMap
    /// privacy consent first; nothing is called without it.
    /// </summary>
    Task<IReadOnlyList<AMapFeatureTestResult>> RunAllAsync(
        IProgress<AMapFeatureTestResult>? progress,
        CancellationToken cancellationToken = default);
}
