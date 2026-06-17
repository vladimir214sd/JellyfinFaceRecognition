using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Configuration;
using Jellyfin.Plugin.FaceRecognition.Models;
using MediaBrowser.Controller.Entities;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Actor recognition service.
/// </summary>
public interface IRecognitionService
{
    /// <summary>
    /// Recognizes the actor visible near the requested playback position.
    /// </summary>
    Task<RecognitionResponse> RecognizeAsync(
        BaseItem item,
        RecognitionRequest request,
        PluginConfiguration configuration,
        CancellationToken cancellationToken);
}

