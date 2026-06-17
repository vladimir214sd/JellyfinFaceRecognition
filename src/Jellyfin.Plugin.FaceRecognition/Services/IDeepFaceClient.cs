using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Configuration;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// DeepFace API client.
/// </summary>
public interface IDeepFaceClient
{
    /// <summary>
    /// Verifies whether two images contain the same person.
    /// </summary>
    Task<DeepFaceVerificationResult> VerifyAsync(
        string framePath,
        string actorImagePath,
        PluginConfiguration configuration,
        CancellationToken cancellationToken);
}

