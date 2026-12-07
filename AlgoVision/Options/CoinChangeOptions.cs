namespace AlgoVision.Options;

/// <summary>
/// Configurable computational guardrails for the Coin Change DP solver.
/// </summary>
public sealed class CoinChangeOptions
{
    public const string SectionName = "CoinChange";

    /// <summary>
    /// Maximum allowed target amount (inclusive). Default is 500.
    /// </summary>
    public int MaxAmount { get; set; } = 500;

    /// <summary>
    /// Maximum allowed number of unique coin denominations. Default is 20.
    /// </summary>
    public int MaxDenominations { get; set; } = 20;

    /// <summary>
    /// Maximum allowed value for a single coin denomination. Default is 1,000,000.
    /// </summary>
    public int MaxDenominationValue { get; set; } = 1_000_000;
}
