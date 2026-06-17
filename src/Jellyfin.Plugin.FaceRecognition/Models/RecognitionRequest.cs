using System;

namespace Jellyfin.Plugin.FaceRecognition.Models;

/// <summary>
/// Recognition request from the Jellyfin Web overlay.
/// </summary>
public sealed class RecognitionRequest
{
    /// <summary>
    /// Gets or sets the current item id.
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Gets or sets the current media source id.
    /// </summary>
    public string? MediaSourceId { get; set; }

    /// <summary>
    /// Gets or sets the current playback position in Jellyfin ticks.
    /// </summary>
    public long PositionTicks { get; set; }
}

