namespace AlgoVision.Models;

/// <summary>
/// Grouped frequency count for a coin denomination used in the optimal solution.
/// </summary>
public sealed class CoinCountItem
{
    public CoinCountItem()
    {
    }

    public CoinCountItem(int coin, int count)
    {
        Coin = coin;
        Count = count;
    }

    /// <summary>
    /// Coin denomination value.
    /// </summary>
    public int Coin { get; init; }

    /// <summary>
    /// Number of times this coin is used in the optimal combination.
    /// </summary>
    public int Count { get; init; }
}
