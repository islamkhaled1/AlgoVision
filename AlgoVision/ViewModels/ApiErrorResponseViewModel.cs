using System.Text.Json.Serialization;

namespace AlgoVision.ViewModels;

/// <summary>
/// Safe JSON error response returned on unexpected server faults without exposing stack traces.
/// </summary>
public sealed class ApiErrorResponseViewModel
{
    [JsonPropertyName("status")]
    public string Status { get; init; } = "ServerError";

    [JsonPropertyName("message")]
    public string Message { get; init; } = "An unexpected error occurred while processing the request.";

    [JsonPropertyName("requestId")]
    public string? RequestId { get; init; }
}
