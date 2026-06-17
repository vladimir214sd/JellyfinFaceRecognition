using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.FaceRecognition.Models;

/// <summary>
/// Normalized response returned to the web overlay.
/// </summary>
public sealed class RecognitionResponse
{
    /// <summary>
    /// Gets or sets the response status.
    /// </summary>
    public string Status { get; set; } = "error";

    /// <summary>
    /// Gets or sets the human-readable status message.
    /// </summary>
    public string StatusMessage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the matched actor name.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the matched actor role.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// Gets or sets the matched person item id.
    /// </summary>
    public Guid? PersonId { get; set; }

    /// <summary>
    /// Gets or sets the matched actor image URL.
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Gets or sets DeepFace distance for the best match.
    /// </summary>
    public double? Distance { get; set; }

    /// <summary>
    /// Gets or sets DeepFace threshold for the best match.
    /// </summary>
    public double? Threshold { get; set; }

    /// <summary>
    /// Gets or sets optional verbose diagnostics.
    /// </summary>
    public Dictionary<string, object?>? Debug { get; set; }

    /// <summary>
    /// Creates an error response.
    /// </summary>
    public static RecognitionResponse Error(string message, Dictionary<string, object?>? debug = null)
    {
        return new RecognitionResponse
        {
            Status = "error",
            StatusMessage = message,
            Debug = debug
        };
    }

    /// <summary>
    /// Creates a no-match response.
    /// </summary>
    public static RecognitionResponse NoMatch(string message, Dictionary<string, object?>? debug = null)
    {
        return new RecognitionResponse
        {
            Status = "no_match",
            StatusMessage = message,
            Debug = debug
        };
    }

    /// <summary>
    /// Creates a recognized response.
    /// </summary>
    public static RecognitionResponse Recognized(ActorRecognitionMatch match, Dictionary<string, object?>? debug = null)
    {
        return new RecognitionResponse
        {
            Status = "recognized",
            StatusMessage = "Actor recognized.",
            Name = match.Name,
            Role = match.Role,
            PersonId = match.PersonId,
            ImageUrl = match.ImageUrl,
            Distance = match.Distance,
            Threshold = match.Threshold,
            Debug = debug
        };
    }
}

