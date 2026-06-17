using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FaceRecognition.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FaceRecognition.Services;

/// <summary>
/// HTTP client for DeepFace API.
/// </summary>
public sealed class DeepFaceClient : IDeepFaceClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<DeepFaceClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeepFaceClient"/> class.
    /// </summary>
    public DeepFaceClient(HttpClient httpClient, ILogger<DeepFaceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DeepFaceVerificationResult> VerifyAsync(
        string framePath,
        string actorImagePath,
        PluginConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (!Uri.TryCreate(configuration.DeepFaceServerUrl, UriKind.Absolute, out var baseUri))
            {
                return Error("DeepFace server URL is invalid.", 0, stopwatch.ElapsedMilliseconds, null);
            }

            var endpoint = new Uri(baseUri, "verify");
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, configuration.RequestTimeoutSeconds)));

            var payload = new DeepFaceVerifyPayload
            {
                Img1 = await ToDataUriAsync(framePath, timeoutCts.Token).ConfigureAwait(false),
                Img2 = await ToDataUriAsync(actorImagePath, timeoutCts.Token).ConfigureAwait(false),
                ModelName = configuration.ModelName,
                DetectorBackend = configuration.DetectorBackend,
                DistanceMetric = configuration.DistanceMetric,
                EnforceDetection = configuration.EnforceDetection,
                Align = configuration.Align,
                AntiSpoofing = configuration.AntiSpoofing
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
            };

            if (!string.IsNullOrWhiteSpace(configuration.DeepFaceAuthToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuration.DeepFaceAuthToken.Trim());
            }

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
            stopwatch.Stop();

            var result = ParseBody(body);
            result.IsSuccess = response.IsSuccessStatusCode && string.IsNullOrWhiteSpace(result.Error);
            result.StatusCode = (int)response.StatusCode;
            result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            result.Body = Truncate(body, 4000);

            if (!response.IsSuccessStatusCode && string.IsNullOrWhiteSpace(result.Error))
            {
                result.Error = string.Format(
                    CultureInfo.InvariantCulture,
                    "DeepFace returned HTTP {0}.",
                    (int)response.StatusCode);
            }

            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            return Error("DeepFace request timed out.", 0, stopwatch.ElapsedMilliseconds, null);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogWarning(ex, "DeepFace verification request failed.");
            return Error(ex.Message, 0, stopwatch.ElapsedMilliseconds, ex.ToString());
        }
    }

    private static DeepFaceVerificationResult ParseBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return new DeepFaceVerificationResult { Error = "DeepFace returned an empty response." };
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var error = ReadString(root, "error")
                ?? ReadString(root, "exception")
                ?? ReadString(root, "message");

            return new DeepFaceVerificationResult
            {
                Verified = ReadBoolean(root, "verified") == true,
                Distance = ReadDouble(root, "distance"),
                Threshold = ReadDouble(root, "threshold"),
                Model = ReadString(root, "model"),
                SimilarityMetric = ReadString(root, "similarity_metric"),
                Error = error
            };
        }
        catch (JsonException ex)
        {
            return new DeepFaceVerificationResult
            {
                Error = "DeepFace returned invalid JSON: " + ex.Message
            };
        }
    }

    private static async Task<string> ToDataUriAsync(string path, CancellationToken cancellationToken)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        var mime = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase)
            ? "image/png"
            : "image/jpeg";
        return string.Concat("data:", mime, ";base64,", Convert.ToBase64String(bytes));
    }

    private static DeepFaceVerificationResult Error(string message, int statusCode, long elapsedMilliseconds, string? body)
    {
        return new DeepFaceVerificationResult
        {
            IsSuccess = false,
            StatusCode = statusCode,
            ElapsedMilliseconds = elapsedMilliseconds,
            Error = message,
            Body = body is null ? null : Truncate(body, 4000)
        };
    }

    private static bool? ReadBoolean(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when bool.TryParse(property.GetString(), out var value) => value,
            _ => null
        };
    }

    private static double? ReadDouble(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var number))
        {
            return number;
        }

        return property.ValueKind == JsonValueKind.String
            && double.TryParse(property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                ? number
                : null;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength] + "...";
    }

    private sealed class DeepFaceVerifyPayload
    {
        [JsonPropertyName("img1")]
        public string Img1 { get; set; } = string.Empty;

        [JsonPropertyName("img2")]
        public string Img2 { get; set; } = string.Empty;

        [JsonPropertyName("model_name")]
        public string ModelName { get; set; } = string.Empty;

        [JsonPropertyName("detector_backend")]
        public string DetectorBackend { get; set; } = string.Empty;

        [JsonPropertyName("distance_metric")]
        public string DistanceMetric { get; set; } = string.Empty;

        [JsonPropertyName("enforce_detection")]
        public bool EnforceDetection { get; set; }

        [JsonPropertyName("align")]
        public bool Align { get; set; }

        [JsonPropertyName("anti_spoofing")]
        public bool AntiSpoofing { get; set; }
    }
}

