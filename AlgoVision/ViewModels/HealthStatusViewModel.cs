using System.Text.Json.Serialization;

namespace AlgoVision.ViewModels;

/// <summary>
/// Strongly typed JSON response returned by GET /CoinChange/Health.
/// </summary>
public sealed class HealthStatusViewModel
{
    [JsonPropertyName("status")]
    public string Status { get; init; } = "healthy";

    [JsonPropertyName("service")]
    public string Service { get; init; } = "AlgoVision";
}
