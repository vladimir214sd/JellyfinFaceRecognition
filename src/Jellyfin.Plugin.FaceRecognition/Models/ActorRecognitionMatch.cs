using System;

namespace Jellyfin.Plugin.FaceRecognition.Models;

/// <summary>
/// Matched actor details.
/// </summary>
public sealed class ActorRecognitionMatch
{
    /// <summary>
    /// Gets or sets the actor name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the actor role in the current item.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// Gets or sets the Jellyfin person item id.
    /// </summary>
    public Guid PersonId { get; set; }

    /// <summary>
    /// Gets or sets the Jellyfin image URL for the actor.
    /// </summary>
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the DeepFace distance.
    /// </summary>
    public double? Distance { get; set; }

    /// <summary>
    /// Gets or sets the DeepFace threshold.
    /// </summary>
    public double? Threshold { get; set; }
}

