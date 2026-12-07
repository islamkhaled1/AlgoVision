namespace AlgoVision.Models;

/// <summary>
/// Domain input for the Coin Change dynamic programming solver.
/// </summary>
public sealed class CoinChangeInput
{
    public CoinChangeInput()
    {
    }

    public CoinChangeInput(int targetAmount, IReadOnlyList<int>? denominations)
    {
        TargetAmount = targetAmount;
        Denominations = denominations ?? Array.Empty<int>();
    }

    /// <summary>
    /// Target amount to compose using the fewest coins.
    /// </summary>
    public int TargetAmount { get; init; }

    /// <summary>
    /// Available coin denominations (unlimited supply of each).
    /// </summary>
    public IReadOnlyList<int> Denominations { get; init; } = Array.Empty<int>();
}
