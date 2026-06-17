using System;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Models;
using Jellyfin.Plugin.FaceRecognition.Services;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FaceRecognition.Controllers;

/// <summary>
/// Recognition API consumed by the Jellyfin Web overlay.
/// </summary>
[ApiController]
[Authorize]
[Route("Plugins/FaceRecognition")]
public sealed class RecognitionController : ControllerBase
{
    private readonly ILibraryManager _libraryManager;
    private readonly IRecognitionService _recognitionService;
    private readonly ILogger<RecognitionController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecognitionController"/> class.
    /// </summary>
    public RecognitionController(
        ILibraryManager libraryManager,
        IRecognitionService recognitionService,
        ILogger<RecognitionController> logger)
    {
        _libraryManager = libraryManager;
        _recognitionService = recognitionService;
        _logger = logger;
    }

    /// <summary>
    /// Recognizes the actor visible near the requested item position.
    /// </summary>
    [HttpPost("Recognize")]
    [ProducesResponseType(typeof(RecognitionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RecognitionResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecognitionResponse>> Recognize(
        [FromBody] RecognitionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ItemId == Guid.Empty)
        {
            _logger.LogWarning("Face recognition request rejected because item id is empty.");
            return BadRequest(RecognitionResponse.Error("ItemId is required."));
        }

        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            _logger.LogWarning("Face recognition request rejected because plugin instance is not initialized.");
            return BadRequest(RecognitionResponse.Error("Plugin is not initialized."));
        }

        var item = _libraryManager.GetItemById(request.ItemId);
        if (item is null)
        {
            _logger.LogWarning("Face recognition request item was not found: {ItemId}", request.ItemId);
            return NotFound();
        }

        _logger.LogInformation(
            "Face recognition request received for item {ItemId}, media source {MediaSourceId}, position {PositionTicks}.",
            request.ItemId,
            request.MediaSourceId,
            request.PositionTicks);

        var result = await _recognitionService.RecognizeAsync(
            item,
            request,
            plugin.Configuration,
            cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Face recognition completed for item {ItemId}, status {Status}: {StatusMessage}",
            request.ItemId,
            result.Status,
            result.StatusMessage);

        return Ok(result);
    }
}

