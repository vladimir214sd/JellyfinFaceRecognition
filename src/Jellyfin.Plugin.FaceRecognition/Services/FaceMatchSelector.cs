using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.FaceRecognition.Models;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Selects the best verified DeepFace match.
/// </summary>
public static class FaceMatchSelector
{
    /// <summary>
    /// Selects the verified match with the smallest distance.
    /// </summary>
    public static ActorRecognitionMatch? SelectBest(IEnumerable<(ActorCandidate Candidate, DeepFaceVerificationResult Result)> results)
    {
        var best = results
            .Where(result => result.Result.IsSuccess && result.Result.Verified && result.Result.Distance.HasValue)
            .OrderBy(result => result.Result.Distance!.Value)
            .FirstOrDefault();

        if (best.Candidate is null)
        {
            return null;
        }

        return new ActorRecognitionMatch
        {
            Name = best.Candidate.Name,
            Role = best.Candidate.Role,
            PersonId = best.Candidate.PersonId,
            ImageUrl = best.Candidate.ImageUrl,
            Distance = best.Result.Distance,
            Threshold = best.Result.Threshold
        };
    }
}

