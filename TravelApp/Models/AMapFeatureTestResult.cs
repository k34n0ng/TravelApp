namespace TravelApp.Models;

/// <summary>Outcome of one AMap feature test (temporary AMap full-capability test).</summary>
public enum AMapFeatureTestOutcome
{
    /// <summary>Not run (for example not supported on this platform, or no consent).</summary>
    NotRun,

    /// <summary>The call succeeded and returned data.</summary>
    Works,

    /// <summary>The call succeeded but returned no data.</summary>
    NoResult,

    /// <summary>AMap refused the request: key, signature, entitlement, privilege or quota error.</summary>
    Refused,

    /// <summary>Any other failure (network, parameters, SDK exception).</summary>
    Failed
}

/// <summary>Provider-agnostic result of one AMap feature test. Never contains credentials.</summary>
public sealed class AMapFeatureTestResult
{
    public required string Feature { get; init; }

    public required AMapFeatureTestOutcome Outcome { get; init; }

    /// <summary>AMap error code, when AMap returned one (1000 = success).</summary>
    public int? ErrorCode { get; init; }

    /// <summary>What happened: result summary, or AMap's error message and its meaning.</summary>
    public required string Detail { get; init; }

    public TimeSpan Duration { get; init; }

    public string OutcomeText => ErrorCode is { } code ? $"{Outcome} (AMap {code})" : Outcome.ToString();

    public string DurationText => $"{Duration.TotalMilliseconds:0} ms";
}
