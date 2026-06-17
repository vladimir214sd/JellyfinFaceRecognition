using System.Net.Http;
using Jellyfin.Plugin.FaceRecognition.Middleware;
using Jellyfin.Plugin.FaceRecognition.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.FaceRecognition;

/// <summary>
/// Registers plugin services with Jellyfin's dependency injection container.
/// </summary>
public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<HttpClient>();
        serviceCollection.AddSingleton<IDeepFaceClient, DeepFaceClient>();
        serviceCollection.AddSingleton<IFrameExtractor, FfmpegFrameExtractor>();
        serviceCollection.AddSingleton<IRecognitionService, RecognitionService>();
        serviceCollection.AddSingleton<IStartupFilter, WebOverlayStartupFilter>();
    }
}

