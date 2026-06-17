using System;
using System.Collections.Generic;
using System.Globalization;
using Jellyfin.Plugin.FaceRecognition.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FaceRecognition;

/// <summary>
/// Main plugin entry point.
/// </summary>
public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    public Plugin(
        IApplicationPaths applicationPaths,
        IXmlSerializer xmlSerializer,
        ILogger<Plugin> logger,
        IServerConfigurationManager serverConfigurationManager)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
        Logger = logger;
        ServerConfigurationManager = serverConfigurationManager;
    }

    /// <inheritdoc />
    public override string Name => "Face Recognition";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("f716b3d7-3a13-44d9-81af-93c1b41dc4f7");

    /// <summary>
    /// Gets the current plugin instance.
    /// </summary>
    public static Plugin? Instance { get; private set; }

    /// <summary>
    /// Gets the plugin logger.
    /// </summary>
    internal ILogger<Plugin> Logger { get; }

    /// <summary>
    /// Gets Jellyfin server configuration manager.
    /// </summary>
    internal IServerConfigurationManager ServerConfigurationManager { get; }

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}.Configuration.configPage.html",
                    GetType().Namespace)
            }
        ];
    }
}

