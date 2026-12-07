namespace AlgoVision.ViewModels;

/// <summary>
/// Represents a curated Coin Change example preset displayed on the visualizer page.
/// </summary>
public sealed class CoinChangeExamplePreset
{
    public string Id { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int TargetAmount { get; init; }

    public string Denominations { get; init; } = string.Empty;

    public string Tag { get; init; } = string.Empty;
}
