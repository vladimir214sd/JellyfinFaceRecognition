using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.FaceRecognition.Configuration;

/// <summary>
/// Persistent plugin settings.
/// </summary>
public sealed class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the DeepFace API server base URL.
    /// </summary>
    public string DeepFaceServerUrl { get; set; } = "http://localhost:5005";

    /// <summary>
    /// Gets or sets the optional DeepFace bearer token.
    /// </summary>
    public string DeepFaceAuthToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the FFmpeg executable path.
    /// </summary>
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>
    /// Gets or sets a value indicating whether the player overlay is injected into Jellyfin Web.
    /// </summary>
    public bool EnableWebOverlay { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether server responses include verbose diagnostics.
    /// </summary>
    public bool EnableDebugMode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the web overlay shows server diagnostics.
    /// </summary>
    public bool ShowOverlayDebugInfo { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace recognition model name.
    /// </summary>
    public string ModelName { get; set; } = "VGG-Face";

    /// <summary>
    /// Gets or sets the DeepFace detector backend.
    /// </summary>
    public string DetectorBackend { get; set; } = "opencv";

    /// <summary>
    /// Gets or sets the DeepFace distance metric.
    /// </summary>
    public string DistanceMetric { get; set; } = "cosine";

    /// <summary>
    /// Gets or sets a value indicating whether DeepFace must detect a face in both images.
    /// </summary>
    public bool EnforceDetection { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether DeepFace aligns faces before recognition.
    /// </summary>
    public bool Align { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether DeepFace anti-spoofing is enabled.
    /// </summary>
    public bool AntiSpoofing { get; set; }

    /// <summary>
    /// Gets or sets request timeout in seconds.
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Gets or sets the maximum number of actors to compare per request.
    /// </summary>
    public int MaxActorsToCompare { get; set; } = 25;

    /// <summary>
    /// Gets or sets web-client pause debounce in milliseconds.
    /// </summary>
    public int PauseDebounceMilliseconds { get; set; } = 2500;

    /// <summary>
    /// Gets or sets web-client cache position window in seconds.
    /// </summary>
    public int CacheWindowSeconds { get; set; } = 10;
}

