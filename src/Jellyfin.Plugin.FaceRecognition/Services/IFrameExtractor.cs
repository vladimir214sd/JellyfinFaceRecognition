using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Configuration;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Extracts video frames.
/// </summary>
public interface IFrameExtractor
{
    /// <summary>
    /// Extracts a JPEG frame at the requested playback position.
    /// </summary>
    Task<ExtractedFrame> ExtractFrameAsync(
        string mediaPath,
        long positionTicks,
        PluginConfiguration configuration,
        CancellationToken cancellationToken);
}

