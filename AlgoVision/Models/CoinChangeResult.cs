namespace AlgoVision.Models;

/// <summary>
/// Complete domain result returned by the Coin Change DP solver,
/// including validation issues, final DP tables, optimal reconstruction,
/// execution trace, and real measured execution time.
/// </summary>
public sealed class CoinChangeResult
{
    public const string StatusOptimalSolutionFound = "OptimalSolutionFound";
    public const string StatusNoSolution = "NoSolution";
    public const string StatusZeroTarget = "ZeroTarget";
    public const string StatusInvalidInput = "InvalidInput";

    public const string DefaultTimeComplexity = "O(n × A)";
    public const string DefaultSpaceComplexity = "O(A)";

    public bool IsValid { get; init; }

    public bool IsSolvable { get; init; }

    public string Status { get; init; } = string.Empty;

    public string StatusLabel { get; init; } = string.Empty;

    public int TargetAmount { get; init; }

    public IReadOnlyList<int> NormalizedDenominations { get; init; } = Array.Empty<int>();

    public int RemovedDuplicateCount { get; init; }

    public int? MinimumCoins { get; init; }

    public IReadOnlyList<int> SelectedCoins { get; init; } = Array.Empty<int>();

    public IReadOnlyList<CoinCountItem> SelectedCoinCounts { get; init; } = Array.Empty<CoinCountItem>();

    public IReadOnlyList<ReconstructionHop> ReconstructionPath { get; init; } = Array.Empty<ReconstructionHop>();

    public IReadOnlyList<int?> DpTable { get; init; } = Array.Empty<int?>();

    public IReadOnlyList<int?> CoinUsedTable { get; init; } = Array.Empty<int?>();

    public IReadOnlyList<AlgorithmStep> Steps { get; init; } = Array.Empty<AlgorithmStep>();

    public int TotalSteps { get; init; }

    public int TotalUpdates { get; init; }

    public string TimeComplexity { get; init; } = DefaultTimeComplexity;

    public string SpaceComplexity { get; init; } = DefaultSpaceComplexity;

    public double MeasuredExecutionMs { get; init; }

    public string SummaryMessage { get; init; } = string.Empty;

    public IReadOnlyList<ValidationIssue> ValidationErrors { get; init; } = Array.Empty<ValidationIssue>();
}
