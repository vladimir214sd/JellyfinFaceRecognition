# Jellyfin Face Recognition

Jellyfin plugin that recognizes actors in the paused video frame with a DeepFace API server.

## Requirements

- Jellyfin 10.10.x
- .NET 8 SDK for building
- FFmpeg available to the Jellyfin server process
- DeepFace API server, for example `http://localhost:5005`

## Build

```powershell
dotnet build .\src\Jellyfin.Plugin.FaceRecognition\Jellyfin.Plugin.FaceRecognition.csproj
```

## Test

```powershell
dotnet test .\tests\Jellyfin.Plugin.FaceRecognition.Tests\Jellyfin.Plugin.FaceRecognition.Tests.csproj
```

## Package

```powershell
.\scripts\package.ps1 -Version 1.0.0.0
```

## Runtime Flow

When Jellyfin Web playback is paused, the injected overlay sends the current item and position to the plugin. The plugin extracts one JPEG frame with FFmpeg, compares it against actor primary images from the current item metadata using DeepFace `/verify`, and returns the best verified match.
