using System.Text.Json.Serialization;
using AlgoVision.Models;

namespace AlgoVision.ViewModels;

/// <summary>
/// Strongly typed JSON response contract returned by POST /CoinChange/Execute.
/// </summary>
public sealed class CoinChangeResultViewModel
{
    [JsonPropertyName("isValid")]
    public bool IsValid { get; init; }

    [JsonPropertyName("isSolvable")]
    public bool IsSolvable { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("statusLabel")]
    public string StatusLabel { get; init; } = string.Empty;

    [JsonPropertyName("targetAmount")]
    public int TargetAmount { get; init; }

    [JsonPropertyName("denominations")]
    public IReadOnlyList<int> Denominations { get; init; } = Array.Empty<int>();

    [JsonPropertyName("removedDuplicateCount")]
    public int RemovedDuplicateCount { get; init; }

    [JsonPropertyName("minimumCoins")]
    public int? MinimumCoins { get; init; }

    [JsonPropertyName("selectedCoins")]
    public IReadOnlyList<int> SelectedCoins { get; init; } = Array.Empty<int>();

    [JsonPropertyName("selectedCoinCounts")]
    public IReadOnlyList<CoinCountItem> SelectedCoinCounts { get; init; } = Array.Empty<CoinCountItem>();

    [JsonPropertyName("reconstructionPath")]
    public IReadOnlyList<ReconstructionHop> ReconstructionPath { get; init; } = Array.Empty<ReconstructionHop>();

    [JsonPropertyName("dpTable")]
    public IReadOnlyList<int?> DpTable { get; init; } = Array.Empty<int?>();

    [JsonPropertyName("coinUsedTable")]
    public IReadOnlyList<int?> CoinUsedTable { get; init; } = Array.Empty<int?>();

    [JsonPropertyName("steps")]
    public IReadOnlyList<AlgorithmStep> Steps { get; init; } = Array.Empty<AlgorithmStep>();

    [JsonPropertyName("totalSteps")]
    public int TotalSteps { get; init; }

    [JsonPropertyName("totalUpdates")]
    public int TotalUpdates { get; init; }

    [JsonPropertyName("timeComplexity")]
    public string TimeComplexity { get; init; } = CoinChangeResult.DefaultTimeComplexity;

    [JsonPropertyName("spaceComplexity")]
    public string SpaceComplexity { get; init; } = CoinChangeResult.DefaultSpaceComplexity;

    [JsonPropertyName("measuredExecutionMs")]
    public double MeasuredExecutionMs { get; init; }

    [JsonPropertyName("summaryMessage")]
    public string SummaryMessage { get; init; } = string.Empty;

    [JsonPropertyName("validationErrors")]
    public IReadOnlyList<ValidationIssue> ValidationErrors { get; init; } = Array.Empty<ValidationIssue>();

    /// <summary>
    /// Maps a domain <see cref="CoinChangeResult"/> into its public JSON response ViewModel.
    /// </summary>
    public static CoinChangeResultViewModel FromResult(CoinChangeResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new CoinChangeResultViewModel
        {
            IsValid = result.IsValid,
            IsSolvable = result.IsSolvable,
            Status = result.Status,
            StatusLabel = result.StatusLabel,
            TargetAmount = result.TargetAmount,
            Denominations = result.NormalizedDenominations,
            RemovedDuplicateCount = result.RemovedDuplicateCount,
            MinimumCoins = result.MinimumCoins,
            SelectedCoins = result.SelectedCoins,
            SelectedCoinCounts = result.SelectedCoinCounts,
            ReconstructionPath = result.ReconstructionPath,
            DpTable = result.DpTable,
            CoinUsedTable = result.CoinUsedTable,
            Steps = result.Steps,
            TotalSteps = result.TotalSteps,
            TotalUpdates = result.TotalUpdates,
            TimeComplexity = result.TimeComplexity,
            SpaceComplexity = result.SpaceComplexity,
            MeasuredExecutionMs = result.MeasuredExecutionMs,
            SummaryMessage = result.SummaryMessage,
            ValidationErrors = result.ValidationErrors
        };
    }
}
