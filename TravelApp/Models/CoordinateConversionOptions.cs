namespace TravelApp.Models;

/// <summary>
/// Numerical settings for the iterative GCJ-02 to WGS-84 inverse. The forward
/// (WGS-84 to GCJ-02) transformation is closed-form and ignores these settings.
/// </summary>
/// <remarks>
/// The default tolerance of 0.1 m tightens NUMERICAL CONVERGENCE of the inverse only.
/// It does not improve real-world coordinate accuracy, which is limited by the accuracy
/// of the source GCJ-02 coordinate, the GCJ-02 formula itself, and any independent
/// reference data.
/// </remarks>
public sealed class CoordinateConversionOptions
{
    /// <summary>Default numerical tolerance: 0.1 m.</summary>
    public const double DefaultToleranceMetres = 0.1;

    /// <summary>Default iteration limit: 20.</summary>
    public const int DefaultMaxIterations = 20;

    /// <summary>Default options: 0.1 m tolerance, 20 iterations.</summary>
    public static CoordinateConversionOptions Default { get; } = new();

    /// <summary>
    /// Maximum accepted numerical residual, in metres: the distance between
    /// forward(result) and the input GCJ-02 coordinate. Measures numerical convergence
    /// only, not real-world accuracy. Must be finite and greater than zero.
    /// </summary>
    public double ToleranceMetres { get; init; } = DefaultToleranceMetres;

    /// <summary>Maximum number of inverse iterations. Must be at least 1.</summary>
    public int MaxIterations { get; init; } = DefaultMaxIterations;
}
