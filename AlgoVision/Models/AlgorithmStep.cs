namespace AlgoVision.Models;

/// <summary>
/// Represents a single deterministic evaluation step in the bottom-up DP trace.
/// Captures both before and after states so forward and backward stepping is lossless.
/// </summary>
public sealed class AlgorithmStep
{
    public const string ReasonImproved = "Improved";
    public const string ReasonNotBetter = "NotBetter";
    public const string ReasonTieKeptExisting = "TieKeptExisting";
    public const string ReasonPredecessorUnreachable = "PredecessorUnreachable";

    /// <summary>
    /// 1-based sequential index of this step in the execution trace.
    /// </summary>
    public int StepIndex { get; init; }

    /// <summary>
    /// Subproblem amount x currently being evaluated.
    /// </summary>
    public int AmountBeingCalculated { get; init; }

    /// <summary>
    /// Coin denomination c currently being tested against amount x.
    /// </summary>
    public int CoinBeingTried { get; init; }

    /// <summary>
    /// Predecessor subproblem amount (x - c).
    /// </summary>
    public int PredecessorAmount { get; init; }

    /// <summary>
    /// Optimal coin count at dp[x - c], or null if unreachable (infinity).
    /// </summary>
    public int? PredecessorValue { get; init; }

    /// <summary>
    /// Candidate coin count (dp[x - c] + 1), or null if predecessor is unreachable.
    /// </summary>
    public int? CandidateValue { get; init; }

    /// <summary>
    /// Value of dp[x] immediately before evaluating this coin.
    /// </summary>
    public int? BestValueBefore { get; init; }

    /// <summary>
    /// Value of dp[x] immediately after evaluating this coin.
    /// </summary>
    public int? BestValueAfter { get; init; }

    /// <summary>
    /// Value of coinUsed[x] immediately before evaluating this coin.
    /// </summary>
    public int? CoinUsedBefore { get; init; }

    /// <summary>
    /// Value of coinUsed[x] immediately after evaluating this coin.
    /// </summary>
    public int? CoinUsedAfter { get; init; }

    /// <summary>
    /// True if dp[x] was strictly improved during this step.
    /// </summary>
    public bool WasUpdated { get; init; }

    /// <summary>
    /// Decision category: "Improved", "NotBetter", "TieKeptExisting", or "PredecessorUnreachable".
    /// </summary>
    public string DecisionReason { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable explanation of this transition step.
    /// </summary>
    public string Explanation { get; init; } = string.Empty;
}
