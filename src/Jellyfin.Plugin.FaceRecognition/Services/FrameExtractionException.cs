using System;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// Exception thrown when FFmpeg cannot extract a frame.
/// </summary>
public sealed class FrameExtractionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FrameExtractionException"/> class.
    /// </summary>
    public FrameExtractionException(string message, int? exitCode, string commandLine, string standardOutput, string standardError)
        : base(message)
    {
        ExitCode = exitCode;
        CommandLine = commandLine;
        StandardOutput = standardOutput;
        StandardError = standardError;
    }

    /// <summary>
    /// Gets the FFmpeg exit code.
    /// </summary>
    public int? ExitCode { get; }

    /// <summary>
    /// Gets the FFmpeg command line.
    /// </summary>
    public string CommandLine { get; }

    /// <summary>
    /// Gets FFmpeg stdout output.
    /// </summary>
    public string StandardOutput { get; }

    /// <summary>
    /// Gets FFmpeg stderr output.
    /// </summary>
    public string StandardError { get; }
}

