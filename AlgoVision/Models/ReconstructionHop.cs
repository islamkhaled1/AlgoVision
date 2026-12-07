namespace AlgoVision.Models;

/// <summary>
/// Represents a single backtracking transition while reconstructing the optimal coin combination.
/// </summary>
public sealed class ReconstructionHop
{
    public ReconstructionHop()
    {
    }

    public ReconstructionHop(int fromAmount, int coinUsed, int toAmount)
    {
        FromAmount = fromAmount;
        CoinUsed = coinUsed;
        ToAmount = toAmount;
    }

    /// <summary>
    /// Remaining amount before subtracting <see cref="CoinUsed"/>.
    /// </summary>
    public int FromAmount { get; init; }

    /// <summary>
    /// Optimal coin chosen at <see cref="FromAmount"/>.
    /// </summary>
    public int CoinUsed { get; init; }

    /// <summary>
    /// Next remaining amount after subtracting <see cref="CoinUsed"/>.
    /// </summary>
    public int ToAmount { get; init; }
}
