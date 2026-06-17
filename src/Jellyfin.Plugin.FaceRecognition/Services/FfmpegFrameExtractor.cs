using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Extracts a single JPEG frame with FFmpeg.
/// </summary>
public sealed class FfmpegFrameExtractor : IFrameExtractor
{
    private const long TicksPerSecond = 10_000_000;
    private readonly ILogger<FfmpegFrameExtractor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FfmpegFrameExtractor"/> class.
    /// </summary>
    public FfmpegFrameExtractor(ILogger<FfmpegFrameExtractor> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ExtractedFrame> ExtractFrameAsync(
        string mediaPath,
        long positionTicks,
        PluginConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var tempDirectory = Path.Combine(Path.GetTempPath(), "jellyfin-face-recognition");
        Directory.CreateDirectory(tempDirectory);

        var outputPath = Path.Combine(tempDirectory, Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".jpg");
        var seconds = Math.Max(0, positionTicks) / (double)TicksPerSecond;
        var secondText = seconds.ToString("0.###", CultureInfo.InvariantCulture);
        var ffmpegPath = string.IsNullOrWhiteSpace(configuration.FfmpegPath) ? "ffmpeg" : configuration.FfmpegPath;

        using var process = new Process();
        process.StartInfo.FileName = ffmpegPath;
        process.StartInfo.UseShellExecute = false;
        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.StartInfo.CreateNoWindow = true;
        process.StartInfo.ArgumentList.Add("-hide_banner");
        process.StartInfo.ArgumentList.Add("-y");
        process.StartInfo.ArgumentList.Add("-ss");
        process.StartInfo.ArgumentList.Add(secondText);
        process.StartInfo.ArgumentList.Add("-i");
        process.StartInfo.ArgumentList.Add(mediaPath);
        process.StartInfo.ArgumentList.Add("-frames:v");
        process.StartInfo.ArgumentList.Add("1");
        process.StartInfo.ArgumentList.Add("-q:v");
        process.StartInfo.ArgumentList.Add("2");
        process.StartInfo.ArgumentList.Add(outputPath);

        var commandLine = BuildCommandLine(ffmpegPath, process.StartInfo.ArgumentList);

        try
        {
            if (!process.Start())
            {
                throw new FrameExtractionException("FFmpeg did not start.", null, commandLine, string.Empty, string.Empty);
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var stdout = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            stopwatch.Stop();

            if (process.ExitCode != 0 || !File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
            {
                TryDelete(outputPath);
                throw new FrameExtractionException("FFmpeg could not extract a video frame.", process.ExitCode, commandLine, stdout, stderr);
            }

            return new ExtractedFrame
            {
                Path = outputPath,
                CommandLine = commandLine,
                StandardOutput = stdout,
                StandardError = stderr,
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                Length = new FileInfo(outputPath).Length
            };
        }
        catch (FrameExtractionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            TryDelete(outputPath);
            _logger.LogWarning(ex, "FFmpeg frame extraction failed.");
            throw new FrameExtractionException(ex.Message, null, commandLine, string.Empty, ex.ToString());
        }
    }

    private static string BuildCommandLine(string fileName, System.Collections.ObjectModel.Collection<string> arguments)
    {
        return string.Concat(Quote(fileName), " ", string.Join(" ", arguments.Select(Quote)));
    }

    private static string Quote(string value)
    {
        return value.Contains(' ', StringComparison.Ordinal) || value.Contains('"', StringComparison.Ordinal)
            ? "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\""
            : value;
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
