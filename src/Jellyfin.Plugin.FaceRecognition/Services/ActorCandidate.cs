using System;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Actor image candidate for DeepFace comparison.
/// </summary>
public sealed class ActorCandidate
{
    /// <summary>
    /// Gets or sets the actor name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the actor role.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// Gets or sets the person item id.
    /// </summary>
    public Guid PersonId { get; set; }

    /// <summary>
    /// Gets or sets the local actor image path.
    /// </summary>
    public string ImagePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the URL the overlay can use for the person image.
    /// </summary>
    public string ImageUrl { get; set; } = string.Empty;
}

