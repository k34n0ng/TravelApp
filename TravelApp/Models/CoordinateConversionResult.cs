namespace TravelApp.Models;

/// <summary>
/// Result of converting a <see cref="MapPlace"/> between GCJ-02 and WGS-84.
/// </summary>
/// <remarks>
/// <see cref="ResidualMetres"/> reports numerical convergence of the iterative inverse only.
/// It says nothing about how accurate the original coordinate was, or how well the converted
/// coordinate matches independent geographic reference data.
/// </remarks>
public sealed class CoordinateConversionResult
{
    public bool IsSuccess => Status == CoordinateConversionStatus.Success;

    public required CoordinateConversionStatus Status { get; init; }

    /// <summary>
    /// The input place (the same reference that was passed in; never copied or modified).
    /// Its <see cref="MapPlace.Location"/> holds the original coordinates.
    /// </summary>
    public required MapPlace Source { get; init; }

    /// <summary>A new place with converted coordinates; null unless <see cref="IsSuccess"/>.</summary>
    public MapPlace? ConvertedPlace { get; init; }

    public required CoordinateSystem SourceSystem { get; init; }

    public required CoordinateSystem TargetSystem { get; init; }

    /// <summary>
    /// Inverse iterations performed; 1 for the closed-form forward transformation;
    /// 0 when no transformation was attempted.
    /// </summary>
    public int Iterations { get; init; }

    /// <summary>
    /// Final numerical residual of the iterative inverse, in metres. Null for the
    /// closed-form forward transformation and when no transformation was attempted.
    /// </summary>
    public double? ResidualMetres { get; init; }

    /// <summary>Display-safe reason for a non-success status; null on success.</summary>
    public string? ErrorMessage { get; init; }
}
