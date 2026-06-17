using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Jellyfin.Plugin.FaceRecognition.Middleware;

/// <summary>
/// Installs the Jellyfin Web overlay injection middleware.
/// </summary>
public sealed class WebOverlayStartupFilter : IStartupFilter
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseMiddleware<WebOverlayInjectionMiddleware>();
            next(app);
        };
    }
}

