namespace AlgoVision.ViewModels;

/// <summary>
/// Strongly typed ViewModel for rendering the main Coin Change visualizer page.
/// </summary>
public sealed class CoinChangePageViewModel
{
    public int MaxAmount { get; init; }

    public int MaxDenominations { get; init; }

    public int DefaultTargetAmount { get; init; }

    public string DefaultDenominations { get; init; } = string.Empty;

    public IReadOnlyList<CoinChangeExamplePreset> Presets { get; init; } = Array.Empty<CoinChangeExamplePreset>();

    public CoinChangeInputViewModel Input { get; init; } = new();
}
