using System;
using System.Collections.Generic;
using Jellyfin.Plugin.FaceRecognition.Services;
using Xunit;

namespace Jellyfin.Plugin.FaceRecognition.Tests;

public sealed class FaceMatchSelectorTests
{
    [Fact]
    public void SelectBest_ReturnsLowestDistanceVerifiedSuccessfulMatch()
    {
        var actorOne = Candidate("Actor One");
        var actorTwo = Candidate("Actor Two");
        var results = new List<(ActorCandidate Candidate, DeepFaceVerificationResult Result)>
        {
            (actorOne, new DeepFaceVerificationResult { IsSuccess = true, Verified = true, Distance = 0.42, Threshold = 0.6 }),
            (actorTwo, new DeepFaceVerificationResult { IsSuccess = true, Verified = true, Distance = 0.18, Threshold = 0.6 })
        };

        var match = FaceMatchSelector.SelectBest(results);

        Assert.NotNull(match);
        Assert.Equal("Actor Two", match!.Name);
        Assert.Equal(0.18, match.Distance);
        Assert.Equal(0.6, match.Threshold);
    }

    [Fact]
    public void SelectBest_IgnoresErrorsAndUnverifiedMatches()
    {
        var results = new List<(ActorCandidate Candidate, DeepFaceVerificationResult Result)>
        {
            (Candidate("Error Actor"), new DeepFaceVerificationResult { IsSuccess = false, Verified = true, Distance = 0.01 }),
            (Candidate("Unverified Actor"), new DeepFaceVerificationResult { IsSuccess = true, Verified = false, Distance = 0.02 })
        };

        var match = FaceMatchSelector.SelectBest(results);

        Assert.Null(match);
    }

    private static ActorCandidate Candidate(string name)
    {
        return new ActorCandidate
        {
            Name = name,
            Role = "Role",
            PersonId = Guid.NewGuid(),
            ImagePath = "actor.jpg",
            ImageUrl = "/Items/test/Images/Primary"
        };
    }
}

