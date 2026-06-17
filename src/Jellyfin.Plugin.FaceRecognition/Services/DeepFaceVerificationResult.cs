namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Raw DeepFace verification result normalized for matching.
/// </summary>
public sealed class DeepFaceVerificationResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the HTTP/API call succeeded.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether DeepFace verified the identity.
    /// </summary>
    public bool Verified { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace distance.
    /// </summary>
    public double? Distance { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace threshold.
    /// </summary>
    public double? Threshold { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace model reported by the server.
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace similarity metric reported by the server.
    /// </summary>
    public string? SimilarityMetric { get; set; }

    /// <summary>
    /// Gets or sets the HTTP status code.
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Gets or sets the elapsed request time in milliseconds.
    /// </summary>
    public long ElapsedMilliseconds { get; set; }

    /// <summary>
    /// Gets or sets a normalized error message.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Gets or sets a truncated response body for debug diagnostics.
    /// </summary>
    public string? Body { get; set; }
}

