namespace TravelApp.Models;

/// <summary>Verification state of a test-dataset record.</summary>
public enum VerificationStatus
{
    /// <summary>Coordinates and/or address have not been independently verified.</summary>
    PendingVerification = 0,

    /// <summary>GCJ-02 coordinates and an independent WGS-84 reference have been verified against a recorded source.</summary>
    Verified
}
