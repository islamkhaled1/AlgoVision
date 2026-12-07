using System.Diagnostics;
using System.Globalization;
using AlgoVision.Models;
using AlgoVision.Options;
using AlgoVision.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AlgoVision.Services;

/// <summary>
/// Production bottom-up Dynamic Programming solver for the Coin Change problem.
/// Completely decoupled from ASP.NET Core MVC Controllers and Views.
/// </summary>
public sealed class CoinChangeService : ICoinChangeService
{
    private const string TargetAmountField = "targetAmount";
    private const string DenominationsField = "denominations";
    private const string InputField = "input";
    private const int MaxRawTargetInputLength = 64;
    private const int MaxRawDenominationsInputLength = 1000;
    private const int MaxRawDenominationTokens = 200;

    private readonly CoinChangeOptions _options;

    public CoinChangeService(IOptions<CoinChangeOptions> options)
    {
        _options = options?.Value ?? new CoinChangeOptions();
    }

    /// <inheritdoc />
    public CoinChangeResult Solve(CoinChangeInput input)
    {
        if (input is null)
        {
            return BuildInvalidResult(
                0,
                new[] { new ValidationIssue(InputField, "Coin change input cannot be null.") });
        }

        var validationErrors = new List<ValidationIssue>();
        bool hasValidTarget = ValidateTargetAmountRange(input.TargetAmount, validationErrors);

        IReadOnlyList<int> rawDenominations = input.Denominations ?? Array.Empty<int>();
        bool allowEmptyDenominations = hasValidTarget && input.TargetAmount == 0;

        var normalizedDenominations = ValidateAndNormalizeDenominations(
            rawDenominations,
            allowEmptyDenominations,
            validationErrors,
            out int removedDuplicateCount);

        if (validationErrors.Count > 0)
        {
            return BuildInvalidResult(input.TargetAmount, validationErrors);
        }

        return ExecuteDynamicProgramming(input.TargetAmount, normalizedDenominations, removedDuplicateCount);
    }

    /// <inheritdoc />
    public CoinChangeResult ParseAndSolve(string? targetAmountInput, string? denominationsInput)
    {
        var validationErrors = new List<ValidationIssue>();
        bool hasValidTarget = false;
        int parsedTargetAmount = 0;

        string trimmedTarget = targetAmountInput?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedTarget) ||
            trimmedTarget.Length > MaxRawTargetInputLength ||
            !int.TryParse(trimmedTarget, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedTargetAmount))
        {
            validationErrors.Add(new ValidationIssue(TargetAmountField, "Please enter a valid target amount."));
        }
        else
        {
            hasValidTarget = ValidateTargetAmountRange(parsedTargetAmount, validationErrors);
        }

        bool allowEmptyDenominations = hasValidTarget && parsedTargetAmount == 0;
        List<int> normalizedDenominations = new();
        int removedDuplicateCount = 0;

        if (string.IsNullOrWhiteSpace(denominationsInput))
        {
            if (!allowEmptyDenominations)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    "Please enter at least one denomination for a positive target."));
            }
        }
        else if (denominationsInput.Length > MaxRawDenominationsInputLength)
        {
            validationErrors.Add(new ValidationIssue(
                DenominationsField,
                $"Coin denominations input cannot exceed {MaxRawDenominationsInputLength} characters."));
        }
        else
        {
            string[] segments = denominationsInput.Split(',');
            if (segments.Length > MaxRawDenominationTokens)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    $"Too many denomination entries supplied (maximum {MaxRawDenominationTokens} raw entries)."));
            }
            else
            {
            var parsedValues = new List<int>(segments.Length);
            bool hasFormatError = false;
            bool hasNonPositiveError = false;
            bool hasExceedsMaxError = false;

            foreach (string segment in segments)
            {
                string token = segment.Trim();
                if (string.IsNullOrEmpty(token) ||
                    !int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                {
                    hasFormatError = true;
                    continue;
                }

                if (value <= 0)
                {
                    hasNonPositiveError = true;
                    continue;
                }

                if (value > _options.MaxDenominationValue)
                {
                    hasExceedsMaxError = true;
                    continue;
                }

                parsedValues.Add(value);
            }

            if (hasFormatError)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    "Coin denominations must be positive integers separated by commas."));
            }

            if (hasNonPositiveError)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    "Coin denominations must be positive integers."));
            }

            if (hasExceedsMaxError)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    $"Coin denominations cannot exceed {_options.MaxDenominationValue}."));
            }

            if (!hasFormatError && !hasNonPositiveError && !hasExceedsMaxError)
            {
                normalizedDenominations = parsedValues
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();

                removedDuplicateCount = parsedValues.Count - normalizedDenominations.Count;

                if (normalizedDenominations.Count > _options.MaxDenominations)
                {
                    validationErrors.Add(new ValidationIssue(
                        DenominationsField,
                        $"A maximum of {_options.MaxDenominations} unique coin denominations is supported."));
                }
            }
            }
        }

        if (validationErrors.Count > 0)
        {
            return BuildInvalidResult(parsedTargetAmount, validationErrors);
        }

        return ExecuteDynamicProgramming(parsedTargetAmount, normalizedDenominations, removedDuplicateCount);
    }

    private bool ValidateTargetAmountRange(int targetAmount, List<ValidationIssue> validationErrors)
    {
        if (targetAmount < 0)
        {
            validationErrors.Add(new ValidationIssue(TargetAmountField, "Target amount cannot be negative."));
            return false;
        }

        if (targetAmount > _options.MaxAmount)
        {
            validationErrors.Add(new ValidationIssue(
                TargetAmountField,
                $"The maximum supported target amount ({_options.MaxAmount}) has been exceeded."));
            return false;
        }

        return true;
    }

    private List<int> ValidateAndNormalizeDenominations(
        IReadOnlyList<int> rawDenominations,
        bool allowEmptyDenominations,
        List<ValidationIssue> validationErrors,
        out int removedDuplicateCount)
    {
        removedDuplicateCount = 0;

        if (rawDenominations.Count == 0)
        {
            if (!allowEmptyDenominations)
            {
                validationErrors.Add(new ValidationIssue(
                    DenominationsField,
                    "Please enter at least one denomination for a positive target."));
            }

            return new List<int>();
        }

        bool hasNonPositiveError = false;
        bool hasExceedsMaxError = false;

        foreach (int value in rawDenominations)
        {
            if (value <= 0)
            {
                hasNonPositiveError = true;
            }
            else if (value > _options.MaxDenominationValue)
            {
                hasExceedsMaxError = true;
            }
        }

        if (hasNonPositiveError)
        {
            validationErrors.Add(new ValidationIssue(
                DenominationsField,
                "Coin denominations must be positive integers."));
        }

        if (hasExceedsMaxError)
        {
            validationErrors.Add(new ValidationIssue(
                DenominationsField,
                $"Coin denominations cannot exceed {_options.MaxDenominationValue}."));
        }

        if (hasNonPositiveError || hasExceedsMaxError)
        {
            return new List<int>();
        }

        var normalized = rawDenominations
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        removedDuplicateCount = rawDenominations.Count - normalized.Count;

        if (normalized.Count > _options.MaxDenominations)
        {
            validationErrors.Add(new ValidationIssue(
                DenominationsField,
                $"A maximum of {_options.MaxDenominations} unique coin denominations is supported."));
            return new List<int>();
        }

        return normalized;
    }

    private static CoinChangeResult ExecuteDynamicProgramming(
        int targetAmount,
        IReadOnlyList<int> normalizedCoins,
        int removedDuplicateCount)
    {
        var stopwatch = Stopwatch.StartNew();

        var dp = new int?[targetAmount + 1];
        var coinUsed = new int?[targetAmount + 1];
        dp[0] = 0;

        var steps = new List<AlgorithmStep>();
        int totalUpdates = 0;
        int stepIndex = 0;

        for (int amount = 1; amount <= targetAmount; amount++)
        {
            foreach (int coin in normalizedCoins)
            {
                // Coins are sorted ascending; any subsequent coin will also exceed amount.
                if (coin > amount)
                {
                    break;
                }

                stepIndex++;
                int predecessorAmount = amount - coin;
                int? predecessorValue = dp[predecessorAmount];
                int? bestBefore = dp[amount];
                int? coinBefore = coinUsed[amount];

                if (!predecessorValue.HasValue)
                {
                    steps.Add(new AlgorithmStep
                    {
                        StepIndex = stepIndex,
                        AmountBeingCalculated = amount,
                        CoinBeingTried = coin,
                        PredecessorAmount = predecessorAmount,
                        PredecessorValue = null,
                        CandidateValue = null,
                        BestValueBefore = bestBefore,
                        BestValueAfter = bestBefore,
                        CoinUsedBefore = coinBefore,
                        CoinUsedAfter = coinBefore,
                        WasUpdated = false,
                        DecisionReason = AlgorithmStep.ReasonPredecessorUnreachable,
                        Explanation = $"Amount {amount} with coin {coin}: predecessor dp[{predecessorAmount}] is unreachable (∞), so dp[{amount}] remains unchanged."
                    });
                    continue;
                }

                // Overflow-safe: dp values never use int.MaxValue and are bounded by targetAmount <= MaxAmount.
                int candidate = checked(predecessorValue.Value + 1);
                bool wasUpdated;
                string decisionReason;
                string explanation;

                if (!bestBefore.HasValue || candidate < bestBefore.Value)
                {
                    dp[amount] = candidate;
                    coinUsed[amount] = coin;
                    totalUpdates++;
                    wasUpdated = true;
                    decisionReason = AlgorithmStep.ReasonImproved;

                    string beforeText = bestBefore.HasValue
                        ? bestBefore.Value.ToString(CultureInfo.InvariantCulture)
                        : "∞";

                    explanation = $"Amount {amount} with coin {coin}: dp[{predecessorAmount}] + 1 = {predecessorValue.Value} + 1 = {candidate}, improving dp[{amount}] from {beforeText} to {candidate}.";
                }
                else if (candidate == bestBefore.Value)
                {
                    wasUpdated = false;
                    decisionReason = AlgorithmStep.ReasonTieKeptExisting;
                    explanation = $"Amount {amount} with coin {coin}: dp[{predecessorAmount}] + 1 = {candidate} ties current best dp[{amount}] = {bestBefore.Value}; keeping existing coin {coinBefore}.";
                }
                else
                {
                    wasUpdated = false;
                    decisionReason = AlgorithmStep.ReasonNotBetter;
                    explanation = $"Amount {amount} with coin {coin}: dp[{predecessorAmount}] + 1 = {candidate} does not improve current best dp[{amount}] = {bestBefore.Value}; no update.";
                }

                steps.Add(new AlgorithmStep
                {
                    StepIndex = stepIndex,
                    AmountBeingCalculated = amount,
                    CoinBeingTried = coin,
                    PredecessorAmount = predecessorAmount,
                    PredecessorValue = predecessorValue,
                    CandidateValue = candidate,
                    BestValueBefore = bestBefore,
                    BestValueAfter = dp[amount],
                    CoinUsedBefore = coinBefore,
                    CoinUsedAfter = coinUsed[amount],
                    WasUpdated = wasUpdated,
                    DecisionReason = decisionReason,
                    Explanation = explanation
                });
            }
        }

        if (targetAmount == 0)
        {
            stopwatch.Stop();
            return new CoinChangeResult
            {
                IsValid = true,
                IsSolvable = true,
                Status = CoinChangeResult.StatusZeroTarget,
                StatusLabel = "Zero Target",
                TargetAmount = 0,
                NormalizedDenominations = normalizedCoins,
                RemovedDuplicateCount = removedDuplicateCount,
                MinimumCoins = 0,
                SelectedCoins = Array.Empty<int>(),
                SelectedCoinCounts = Array.Empty<CoinCountItem>(),
                ReconstructionPath = Array.Empty<ReconstructionHop>(),
                DpTable = dp,
                CoinUsedTable = coinUsed,
                Steps = steps,
                TotalSteps = 0,
                TotalUpdates = 0,
                TimeComplexity = CoinChangeResult.DefaultTimeComplexity,
                SpaceComplexity = CoinChangeResult.DefaultSpaceComplexity,
                MeasuredExecutionMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 4),
                SummaryMessage = "Target amount is 0, so 0 coins are required.",
                ValidationErrors = Array.Empty<ValidationIssue>()
            };
        }

        int? minimumCoins = dp[targetAmount];
        if (!minimumCoins.HasValue)
        {
            stopwatch.Stop();
            return new CoinChangeResult
            {
                IsValid = true,
                IsSolvable = false,
                Status = CoinChangeResult.StatusNoSolution,
                StatusLabel = "No Solution Exists",
                TargetAmount = targetAmount,
                NormalizedDenominations = normalizedCoins,
                RemovedDuplicateCount = removedDuplicateCount,
                MinimumCoins = null,
                SelectedCoins = Array.Empty<int>(),
                SelectedCoinCounts = Array.Empty<CoinCountItem>(),
                ReconstructionPath = Array.Empty<ReconstructionHop>(),
                DpTable = dp,
                CoinUsedTable = coinUsed,
                Steps = steps,
                TotalSteps = steps.Count,
                TotalUpdates = totalUpdates,
                TimeComplexity = CoinChangeResult.DefaultTimeComplexity,
                SpaceComplexity = CoinChangeResult.DefaultSpaceComplexity,
                MeasuredExecutionMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 4),
                SummaryMessage = $"No solution exists for the selected denominations to reach amount {targetAmount}.",
                ValidationErrors = Array.Empty<ValidationIssue>()
            };
        }

        var (selectedCoins, selectedCoinCounts, reconstructionPath) =
            ReconstructOptimalCoins(targetAmount, minimumCoins.Value, coinUsed);

        stopwatch.Stop();

        string coinWord = minimumCoins.Value == 1 ? "coin" : "coins";
        string equation = string.Join(" + ", selectedCoins);

        return new CoinChangeResult
        {
            IsValid = true,
            IsSolvable = true,
            Status = CoinChangeResult.StatusOptimalSolutionFound,
            StatusLabel = "Optimal Solution Found",
            TargetAmount = targetAmount,
            NormalizedDenominations = normalizedCoins,
            RemovedDuplicateCount = removedDuplicateCount,
            MinimumCoins = minimumCoins.Value,
            SelectedCoins = selectedCoins,
            SelectedCoinCounts = selectedCoinCounts,
            ReconstructionPath = reconstructionPath,
            DpTable = dp,
            CoinUsedTable = coinUsed,
            Steps = steps,
            TotalSteps = steps.Count,
            TotalUpdates = totalUpdates,
            TimeComplexity = CoinChangeResult.DefaultTimeComplexity,
            SpaceComplexity = CoinChangeResult.DefaultSpaceComplexity,
            MeasuredExecutionMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 4),
            SummaryMessage = $"Optimal solution found: minimum {minimumCoins.Value} {coinWord} required to reach amount {targetAmount} ({equation}).",
            ValidationErrors = Array.Empty<ValidationIssue>()
        };
    }

    private static (
        IReadOnlyList<int> SelectedCoins,
        IReadOnlyList<CoinCountItem> SelectedCoinCounts,
        IReadOnlyList<ReconstructionHop> ReconstructionPath)
        ReconstructOptimalCoins(int targetAmount, int expectedCoins, int?[] coinUsed)
    {
        var selectedCoins = new List<int>(expectedCoins);
        var reconstructionPath = new List<ReconstructionHop>(expectedCoins);

        int remaining = targetAmount;
        int hopGuard = 0;

        while (remaining > 0)
        {
            int? usedCoin = coinUsed[remaining];
            if (!usedCoin.HasValue || usedCoin.Value <= 0 || usedCoin.Value > remaining || hopGuard >= expectedCoins)
            {
                throw new InvalidOperationException(
                    $"Coin reconstruction failed at remaining amount {remaining}.");
            }

            int nextRemaining = remaining - usedCoin.Value;
            reconstructionPath.Add(new ReconstructionHop(remaining, usedCoin.Value, nextRemaining));
            selectedCoins.Add(usedCoin.Value);

            remaining = nextRemaining;
            hopGuard++;
        }

        if (selectedCoins.Count != expectedCoins)
        {
            throw new InvalidOperationException(
                $"Coin reconstruction count mismatch: expected {expectedCoins}, got {selectedCoins.Count}.");
        }

        selectedCoins.Sort((left, right) => right.CompareTo(left));

        var selectedCoinCounts = selectedCoins
            .GroupBy(coin => coin)
            .OrderByDescending(group => group.Key)
            .Select(group => new CoinCountItem(group.Key, group.Count()))
            .ToList();

        return (selectedCoins, selectedCoinCounts, reconstructionPath);
    }

    private static CoinChangeResult BuildInvalidResult(
        int targetAmount,
        IReadOnlyList<ValidationIssue> validationErrors)
    {
        string summary = validationErrors.Count == 1
            ? validationErrors[0].Message
            : "Please review and correct the highlighted validation errors.";

        return new CoinChangeResult
        {
            IsValid = false,
            IsSolvable = false,
            Status = CoinChangeResult.StatusInvalidInput,
            StatusLabel = "Invalid Input",
            TargetAmount = targetAmount,
            NormalizedDenominations = Array.Empty<int>(),
            RemovedDuplicateCount = 0,
            MinimumCoins = null,
            SelectedCoins = Array.Empty<int>(),
            SelectedCoinCounts = Array.Empty<CoinCountItem>(),
            ReconstructionPath = Array.Empty<ReconstructionHop>(),
            DpTable = Array.Empty<int?>(),
            CoinUsedTable = Array.Empty<int?>(),
            Steps = Array.Empty<AlgorithmStep>(),
            TotalSteps = 0,
            TotalUpdates = 0,
            TimeComplexity = CoinChangeResult.DefaultTimeComplexity,
            SpaceComplexity = CoinChangeResult.DefaultSpaceComplexity,
            MeasuredExecutionMs = 0,
            SummaryMessage = summary,
            ValidationErrors = validationErrors
        };
    }
}
