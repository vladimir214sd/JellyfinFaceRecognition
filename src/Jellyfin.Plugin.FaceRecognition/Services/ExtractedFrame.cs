namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Extracted frame metadata.
/// </summary>
public sealed class ExtractedFrame
{
    /// <summary>
    /// Gets or sets the frame file path.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the FFmpeg command line used for extraction.
    /// </summary>
    public string CommandLine { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets FFmpeg stderr output.
    /// </summary>
    public string StandardError { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets FFmpeg stdout output.
    /// </summary>
    public string StandardOutput { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets extraction elapsed time in milliseconds.
    /// </summary>
    public long ElapsedMilliseconds { get; set; }

    /// <summary>
    /// Gets or sets the frame size in bytes.
    /// </summary>
    public long Length { get; set; }
}

