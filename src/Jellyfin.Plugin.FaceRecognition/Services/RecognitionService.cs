using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.FaceRecognition.Configuration;
using Jellyfin.Plugin.FaceRecognition.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Recognizes actors in the paused video frame.
/// </summary>
public sealed class RecognitionService : IRecognitionService
{
    private readonly ILibraryManager _libraryManager;
    private readonly IFrameExtractor _frameExtractor;
    private readonly IDeepFaceClient _deepFaceClient;
    private readonly ILogger<RecognitionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecognitionService"/> class.
    /// </summary>
    public RecognitionService(
        ILibraryManager libraryManager,
        IFrameExtractor frameExtractor,
        IDeepFaceClient deepFaceClient,
        ILogger<RecognitionService> logger)
    {
        _libraryManager = libraryManager;
        _frameExtractor = frameExtractor;
        _deepFaceClient = deepFaceClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<RecognitionResponse> RecognizeAsync(
        BaseItem item,
        RecognitionRequest request,
        PluginConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
        var stopwatch = Stopwatch.StartNew();
        var debug = configuration.EnableDebugMode ? CreateDebug(requestId, item, request, configuration) : null;
        ExtractedFrame? frame = null;

        try
        {
            if (string.IsNullOrWhiteSpace(configuration.DeepFaceServerUrl))
            {
                return RecognitionResponse.Error("DeepFace server URL is not configured.", debug);
            }

            var mediaPath = ResolveMediaPath(item, request.MediaSourceId, debug);
            if (string.IsNullOrWhiteSpace(mediaPath))
            {
                return RecognitionResponse.Error("Could not resolve a local media path for this item.", debug);
            }

            frame = await _frameExtractor.ExtractFrameAsync(mediaPath, request.PositionTicks, configuration, cancellationToken).ConfigureAwait(false);
            AddDebug(debug, "ffmpeg", new Dictionary<string, object?>
            {
                ["command"] = frame.CommandLine,
                ["stderr"] = Truncate(frame.StandardError, 4000),
                ["stdout"] = Truncate(frame.StandardOutput, 2000),
                ["elapsedMs"] = frame.ElapsedMilliseconds,
                ["frameBytes"] = frame.Length
            });

            var candidates = ResolveActorCandidates(item, configuration, debug);
            if (candidates.Count == 0)
            {
                return RecognitionResponse.NoMatch("No actor photos were available in this item's metadata.", debug);
            }

            var results = new List<(ActorCandidate Candidate, DeepFaceVerificationResult Result)>();
            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var result = await _deepFaceClient.VerifyAsync(frame.Path, candidate.ImagePath, configuration, cancellationToken).ConfigureAwait(false);
                results.Add((candidate, result));
                AddCandidateDebug(debug, candidate, result);
            }

            var match = FaceMatchSelector.SelectBest(results);
            stopwatch.Stop();
            AddDebug(debug, "elapsedMs", stopwatch.ElapsedMilliseconds);

            if (match is null)
            {
                return RecognitionResponse.NoMatch("No actor face matched this frame.", debug);
            }

            return RecognitionResponse.Recognized(match, debug);
        }
        catch (FrameExtractionException ex)
        {
            stopwatch.Stop();
            _logger.LogWarning(ex, "Frame extraction failed for item {ItemId}.", request.ItemId);
            AddDebug(debug, "ffmpegError", new Dictionary<string, object?>
            {
                ["message"] = ex.Message,
                ["exitCode"] = ex.ExitCode,
                ["command"] = ex.CommandLine,
                ["stdout"] = Truncate(ex.StandardOutput, 2000),
                ["stderr"] = Truncate(ex.StandardError, 4000)
            });
            return RecognitionResponse.Error("Could not extract a frame with FFmpeg.", debug);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Face recognition failed for item {ItemId}.", request.ItemId);
            AddDebug(debug, "exception", ex.ToString());
            AddDebug(debug, "elapsedMs", stopwatch.ElapsedMilliseconds);
            return RecognitionResponse.Error("Face recognition failed.", debug);
        }
        finally
        {
            if (frame is not null)
            {
                TryDelete(frame.Path);
            }
        }
    }

    private string? ResolveMediaPath(BaseItem item, string? mediaSourceId, Dictionary<string, object?>? debug)
    {
        var attempted = new List<string?>();

        try
        {
            var sources = item.GetMediaSources(true);
            AddDebug(debug, "mediaSources", sources.Select(source => new Dictionary<string, object?>
            {
                ["id"] = source.Id,
                ["path"] = source.Path,
                ["protocol"] = source.Protocol.ToString()
            }).ToArray());

            if (!string.IsNullOrWhiteSpace(mediaSourceId))
            {
                var matchingSource = sources.FirstOrDefault(source =>
                    string.Equals(source.Id, mediaSourceId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(source.Id?.Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase), mediaSourceId.Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase), StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(matchingSource?.Path))
                {
                    attempted.Add(matchingSource.Path);
                    if (File.Exists(matchingSource.Path))
                    {
                        AddDebug(debug, "selectedMediaPath", matchingSource.Path);
                        return matchingSource.Path;
                    }
                }
            }

            foreach (var source in sources)
            {
                if (string.IsNullOrWhiteSpace(source.Path))
                {
                    continue;
                }

                attempted.Add(source.Path);
                if (File.Exists(source.Path))
                {
                    AddDebug(debug, "selectedMediaPath", source.Path);
                    return source.Path;
                }
            }
        }
        catch (Exception ex)
        {
            AddDebug(debug, "mediaSourceError", ex.ToString());
        }

        if (!string.IsNullOrWhiteSpace(item.Path))
        {
            attempted.Add(item.Path);
            if (File.Exists(item.Path))
            {
                AddDebug(debug, "selectedMediaPath", item.Path);
                return item.Path;
            }
        }

        AddDebug(debug, "attemptedMediaPaths", attempted.Where(path => !string.IsNullOrWhiteSpace(path)).ToArray());
        return null;
    }

    private IReadOnlyList<ActorCandidate> ResolveActorCandidates(
        BaseItem item,
        PluginConfiguration configuration,
        Dictionary<string, object?>? debug)
    {
        var limit = Math.Max(1, configuration.MaxActorsToCompare);
        var candidates = new List<ActorCandidate>();
        var diagnostics = new List<Dictionary<string, object?>>();
        var people = _libraryManager.GetPeople(item);

        foreach (var person in people.Where(person => person.Type == PersonKind.Actor).Take(limit))
        {
            var entry = new Dictionary<string, object?>
            {
                ["itemId"] = person.ItemId,
                ["name"] = person.Name,
                ["role"] = person.Role
            };

            if (string.IsNullOrWhiteSpace(person.Name))
            {
                entry["skipped"] = "missing name";
                diagnostics.Add(entry);
                continue;
            }

            var personItem = person.ItemId == Guid.Empty
                ? null
                : _libraryManager.GetItemById(person.ItemId);
            personItem ??= _libraryManager.GetPerson(person.Name);
            if (personItem is null)
            {
                entry["skipped"] = "person item not found";
                diagnostics.Add(entry);
                continue;
            }

            entry["personId"] = personItem.Id;
            entry["primaryImagePath"] = personItem.PrimaryImagePath;

            if (string.IsNullOrWhiteSpace(personItem.PrimaryImagePath) || !File.Exists(personItem.PrimaryImagePath))
            {
                entry["skipped"] = "primary image missing";
                diagnostics.Add(entry);
                continue;
            }

            candidates.Add(new ActorCandidate
            {
                Name = person.Name,
                Role = person.Role,
                PersonId = personItem.Id,
                ImagePath = personItem.PrimaryImagePath,
                ImageUrl = "/Items/" + personItem.Id.ToString("N", CultureInfo.InvariantCulture) + "/Images/Primary"
            });
            entry["included"] = true;
            diagnostics.Add(entry);
        }

        AddDebug(debug, "actors", diagnostics);
        return candidates;
    }

    private static Dictionary<string, object?> CreateDebug(
        string requestId,
        BaseItem item,
        RecognitionRequest request,
        PluginConfiguration configuration)
    {
        return new Dictionary<string, object?>
        {
            ["requestId"] = requestId,
            ["itemId"] = request.ItemId,
            ["itemName"] = item.Name,
            ["itemType"] = item.GetType().Name,
            ["mediaSourceId"] = request.MediaSourceId,
            ["positionTicks"] = request.PositionTicks,
            ["deepFaceServerUrl"] = configuration.DeepFaceServerUrl,
            ["modelName"] = configuration.ModelName,
            ["detectorBackend"] = configuration.DetectorBackend,
            ["distanceMetric"] = configuration.DistanceMetric,
            ["enforceDetection"] = configuration.EnforceDetection,
            ["align"] = configuration.Align,
            ["antiSpoofing"] = configuration.AntiSpoofing,
            ["maxActorsToCompare"] = configuration.MaxActorsToCompare
        };
    }

    private static void AddCandidateDebug(Dictionary<string, object?>? debug, ActorCandidate candidate, DeepFaceVerificationResult result)
    {
        if (debug is null)
        {
            return;
        }

        if (!debug.TryGetValue("deepFaceResults", out var current) || current is not List<Dictionary<string, object?>> results)
        {
            results = new List<Dictionary<string, object?>>();
            debug["deepFaceResults"] = results;
        }

        results.Add(new Dictionary<string, object?>
        {
            ["name"] = candidate.Name,
            ["role"] = candidate.Role,
            ["personId"] = candidate.PersonId,
            ["imagePath"] = candidate.ImagePath,
            ["success"] = result.IsSuccess,
            ["verified"] = result.Verified,
            ["distance"] = result.Distance,
            ["threshold"] = result.Threshold,
            ["statusCode"] = result.StatusCode,
            ["elapsedMs"] = result.ElapsedMilliseconds,
            ["error"] = result.Error,
            ["body"] = result.Body
        });
    }

    private static void AddDebug(Dictionary<string, object?>? debug, string key, object? value)
    {
        if (debug is not null)
        {
            debug[key] = value;
        }
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength] + "...";
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }
}
