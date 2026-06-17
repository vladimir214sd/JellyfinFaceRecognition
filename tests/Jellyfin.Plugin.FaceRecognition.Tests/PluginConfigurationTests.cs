using Jellyfin.Plugin.FaceRecognition.Configuration;
using Xunit;

namespace Jellyfin.Plugin.FaceRecognition.Tests;

public sealed class PluginConfigurationTests
{
    [Fact]
    public void Defaults_AreUsableForLocalDeepFaceServer()
    {
        var configuration = new PluginConfiguration();

        Assert.Equal("http://localhost:5005", configuration.DeepFaceServerUrl);
        Assert.Equal("ffmpeg", configuration.FfmpegPath);
        Assert.True(configuration.EnableWebOverlay);
        Assert.Equal("VGG-Face", configuration.ModelName);
        Assert.Equal("opencv", configuration.DetectorBackend);
        Assert.Equal("cosine", configuration.DistanceMetric);
        Assert.True(configuration.EnforceDetection);
        Assert.True(configuration.Align);
        Assert.False(configuration.AntiSpoofing);
        Assert.Equal(30, configuration.RequestTimeoutSeconds);
        Assert.Equal(25, configuration.MaxActorsToCompare);
    }
}

