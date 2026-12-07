using AlgoVision.Models;
using Xunit;

namespace AlgoVision.Tests.TestHelpers;

/// <summary>
/// Reusable invariant verifier for bottom-up Coin Change DP tables, coin reconstruction,
/// and lossless bidirectional execution trace replay (forward and backward).
/// </summary>
internal static class CoinChangeTraceVerifier
{
    /// <summary>
    /// Verifies all DP table, coin-used table, reconstruction, and forward/backward trace replay invariants
    /// on a valid <see cref="CoinChangeResult"/>.
    /// </summary>
    public static void VerifyAllValidResultInvariants(CoinChangeResult result)
    {
        Assert.NotNull(result);
        Assert.True(result.IsValid, $"Expected valid result, got errors: {string.Join("; ", result.ValidationErrors.Select(e => e.Message))}");
        Assert.Empty(result.ValidationErrors);
        Assert.True(result.MeasuredExecutionMs >= 0);

        VerifyTableAndTraceReplayInvariants(
            result.TargetAmount,
            result.NormalizedDenominations,
            result.DpTable,
            result.CoinUsedTable,
            result.Steps,
            result.TotalSteps,
            result.TotalUpdates);

        VerifyReconstructionInvariants(result);
    }

    /// <summary>
    /// Verifies:
    /// 1. Initial visualization state is dp[0] = 0, dp[1..A] = null, coinUsed[0..A] = null.
    /// 2. Every step has contiguous 1-based indexing, valid subproblem/coin bounds, exact arithmetic,
    ///    exact decision reason, and non-empty explanation.
    /// 3. Forward replay from initial state yields 100% equality with backend dpTable and coinUsedTable.
    /// 4. Backward replay from final state to step 0 restores [0, null, ..., null] and [null, ..., null] 100%.
    /// </summary>
    public static void VerifyTableAndTraceReplayInvariants(
        int targetAmount,
        IReadOnlyList<int> normalizedDenominations,
        IReadOnlyList<int?> expectedDpTable,
        IReadOnlyList<int?> expectedCoinUsedTable,
        IReadOnlyList<AlgorithmStep> steps,
        int expectedTotalSteps,
        int expectedTotalUpdates)
    {
        Assert.True(targetAmount >= 0);
        Assert.Equal(targetAmount + 1, expectedDpTable.Count);
        Assert.Equal(targetAmount + 1, expectedCoinUsedTable.Count);
        Assert.Equal(0, expectedDpTable[0]);
        Assert.Null(expectedCoinUsedTable[0]);

        // Denominations must be strictly ascending (sorted & deduplicated) and positive.
        for (int i = 0; i < normalizedDenominations.Count; i++)
        {
            Assert.True(normalizedDenominations[i] > 0);
            if (i > 0)
            {
                Assert.True(
                    normalizedDenominations[i] > normalizedDenominations[i - 1],
                    "Normalized denominations must be strictly ascending.");
            }
        }

        // Reachability consistency between dpTable and coinUsedTable.
        for (int amount = 1; amount <= targetAmount; amount++)
        {
            Assert.Equal(expectedDpTable[amount].HasValue, expectedCoinUsedTable[amount].HasValue);
            if (expectedDpTable[amount].HasValue)
            {
                Assert.True(expectedDpTable[amount]!.Value >= 1);
                Assert.Contains(expectedCoinUsedTable[amount]!.Value, normalizedDenominations);
                Assert.True(expectedCoinUsedTable[amount]!.Value <= amount);
            }
        }

        // Exact step count formula: for each amount 1..A, every coin <= amount is evaluated once.
        int expectedStepCountByFormula = 0;
        foreach (int coin in normalizedDenominations)
        {
            if (coin <= targetAmount)
            {
                expectedStepCountByFormula += targetAmount - coin + 1;
            }
        }

        Assert.Equal(expectedStepCountByFormula, steps.Count);
        Assert.Equal(steps.Count, expectedTotalSteps);
        Assert.Equal(steps.Count(s => s.WasUpdated), expectedTotalUpdates);

        // Initial visualization state: dp[0] = 0, dp[1..A] = null, coinUsed[0..A] = null.
        var workingDp = new int?[targetAmount + 1];
        var workingCoinUsed = new int?[targetAmount + 1];
        workingDp[0] = 0;

        var denominationSet = normalizedDenominations.ToHashSet();
        int previousAmount = 0;
        int previousCoinForSameAmount = 0;

        // Forward replay of every step.
        for (int i = 0; i < steps.Count; i++)
        {
            AlgorithmStep step = steps[i];

            Assert.Equal(i + 1, step.StepIndex);
            Assert.InRange(step.AmountBeingCalculated, 1, targetAmount);
            Assert.Contains(step.CoinBeingTried, denominationSet);
            Assert.True(step.CoinBeingTried <= step.AmountBeingCalculated);
            Assert.False(string.IsNullOrWhiteSpace(step.Explanation));

            // Order check: amount non-decreasing; within same amount, coin strictly increasing.
            if (step.AmountBeingCalculated == previousAmount)
            {
                Assert.True(step.CoinBeingTried > previousCoinForSameAmount);
            }
            else
            {
                Assert.True(step.AmountBeingCalculated > previousAmount);
            }

            previousAmount = step.AmountBeingCalculated;
            previousCoinForSameAmount = step.CoinBeingTried;

            // Predecessor and before-state checks against replayed table.
            int expectedPredecessorAmount = step.AmountBeingCalculated - step.CoinBeingTried;
            Assert.Equal(expectedPredecessorAmount, step.PredecessorAmount);
            Assert.Equal(workingDp[expectedPredecessorAmount], step.PredecessorValue);
            Assert.Equal(workingDp[step.AmountBeingCalculated], step.BestValueBefore);
            Assert.Equal(workingCoinUsed[step.AmountBeingCalculated], step.CoinUsedBefore);

            // Transition arithmetic & decision semantics.
            if (!step.PredecessorValue.HasValue)
            {
                Assert.Null(step.CandidateValue);
                Assert.False(step.WasUpdated);
                Assert.Equal(AlgorithmStep.ReasonPredecessorUnreachable, step.DecisionReason);
                Assert.Equal(step.BestValueBefore, step.BestValueAfter);
                Assert.Equal(step.CoinUsedBefore, step.CoinUsedAfter);
            }
            else
            {
                int expectedCandidate = step.PredecessorValue.Value + 1;
                Assert.Equal(expectedCandidate, step.CandidateValue);

                if (!step.BestValueBefore.HasValue || expectedCandidate < step.BestValueBefore.Value)
                {
                    Assert.True(step.WasUpdated);
                    Assert.Equal(AlgorithmStep.ReasonImproved, step.DecisionReason);
                    Assert.Equal(expectedCandidate, step.BestValueAfter);
                    Assert.Equal(step.CoinBeingTried, step.CoinUsedAfter);
                }
                else if (expectedCandidate == step.BestValueBefore.Value)
                {
                    Assert.False(step.WasUpdated);
                    Assert.Equal(AlgorithmStep.ReasonTieKeptExisting, step.DecisionReason);
                    Assert.Equal(step.BestValueBefore, step.BestValueAfter);
                    Assert.Equal(step.CoinUsedBefore, step.CoinUsedAfter);
                }
                else
                {
                    Assert.False(step.WasUpdated);
                    Assert.Equal(AlgorithmStep.ReasonNotBetter, step.DecisionReason);
                    Assert.Equal(step.BestValueBefore, step.BestValueAfter);
                    Assert.Equal(step.CoinUsedBefore, step.CoinUsedAfter);
                }
            }

            // Apply step forward.
            workingDp[step.AmountBeingCalculated] = step.BestValueAfter;
            workingCoinUsed[step.AmountBeingCalculated] = step.CoinUsedAfter;
        }

        // Forward replay result must match backend tables 100%.
        Assert.Equal(expectedDpTable, workingDp);
        Assert.Equal(expectedCoinUsedTable, workingCoinUsed);

        // Backward replay from final state back to step 0.
        for (int i = steps.Count - 1; i >= 0; i--)
        {
            AlgorithmStep step = steps[i];

            Assert.Equal(step.BestValueAfter, workingDp[step.AmountBeingCalculated]);
            Assert.Equal(step.CoinUsedAfter, workingCoinUsed[step.AmountBeingCalculated]);

            // Revert step backward.
            workingDp[step.AmountBeingCalculated] = step.BestValueBefore;
            workingCoinUsed[step.AmountBeingCalculated] = step.CoinUsedBefore;
        }

        // After stepping all the way back to step 0, initial state must be restored 100%.
        Assert.Equal(0, workingDp[0]);
        Assert.Null(workingCoinUsed[0]);
        for (int amount = 1; amount <= targetAmount; amount++)
        {
            Assert.Null(workingDp[amount]);
            Assert.Null(workingCoinUsed[amount]);
        }
    }

    /// <summary>
    /// Verifies optimal solution reconstruction invariants for zero-target, solvable, and unsolvable results.
    /// </summary>
    public static void VerifyReconstructionInvariants(CoinChangeResult result)
    {
        if (result.TargetAmount == 0)
        {
            Assert.True(result.IsSolvable);
            Assert.Equal(CoinChangeResult.StatusZeroTarget, result.Status);
            Assert.Equal(0, result.MinimumCoins);
            Assert.Empty(result.SelectedCoins);
            Assert.Empty(result.SelectedCoinCounts);
            Assert.Empty(result.ReconstructionPath);
            return;
        }

        if (!result.IsSolvable)
        {
            Assert.Equal(CoinChangeResult.StatusNoSolution, result.Status);
            Assert.Null(result.MinimumCoins);
            Assert.Null(result.DpTable[result.TargetAmount]);
            Assert.Null(result.CoinUsedTable[result.TargetAmount]);
            Assert.Empty(result.SelectedCoins);
            Assert.Empty(result.SelectedCoinCounts);
            Assert.Empty(result.ReconstructionPath);
            return;
        }

        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, result.Status);
        Assert.True(result.MinimumCoins.HasValue);
        int minCoins = result.MinimumCoins!.Value;
        Assert.True(minCoins > 0);
        Assert.Equal(result.DpTable[result.TargetAmount], minCoins);

        // SelectedCoins invariants.
        Assert.Equal(minCoins, result.SelectedCoins.Count);
        Assert.Equal(result.TargetAmount, result.SelectedCoins.Sum());

        var denominationSet = result.NormalizedDenominations.ToHashSet();
        for (int i = 0; i < result.SelectedCoins.Count; i++)
        {
            Assert.Contains(result.SelectedCoins[i], denominationSet);
            if (i > 0)
            {
                Assert.True(
                    result.SelectedCoins[i - 1] >= result.SelectedCoins[i],
                    "SelectedCoins must be sorted descending.");
            }
        }

        // SelectedCoinCounts invariants.
        var expectedCounts = result.SelectedCoins
            .GroupBy(c => c)
            .OrderByDescending(g => g.Key)
            .Select(g => (Coin: g.Key, Count: g.Count()))
            .ToList();

        Assert.Equal(expectedCounts.Count, result.SelectedCoinCounts.Count);
        for (int i = 0; i < expectedCounts.Count; i++)
        {
            Assert.Equal(expectedCounts[i].Coin, result.SelectedCoinCounts[i].Coin);
            Assert.Equal(expectedCounts[i].Count, result.SelectedCoinCounts[i].Count);
        }

        Assert.Equal(result.TargetAmount, result.SelectedCoinCounts.Sum(item => item.Coin * item.Count));
        Assert.Equal(minCoins, result.SelectedCoinCounts.Sum(item => item.Count));

        // ReconstructionPath invariants.
        Assert.Equal(minCoins, result.ReconstructionPath.Count);
        Assert.Equal(result.TargetAmount, result.ReconstructionPath[0].FromAmount);
        Assert.Equal(0, result.ReconstructionPath[^1].ToAmount);

        for (int i = 0; i < result.ReconstructionPath.Count; i++)
        {
            ReconstructionHop hop = result.ReconstructionPath[i];
            Assert.Equal(result.CoinUsedTable[hop.FromAmount], hop.CoinUsed);
            Assert.Equal(hop.FromAmount - hop.CoinUsed, hop.ToAmount);
            Assert.Equal(result.DpTable[hop.ToAmount]!.Value + 1, result.DpTable[hop.FromAmount]!.Value);

            if (i > 0)
            {
                Assert.Equal(result.ReconstructionPath[i - 1].ToAmount, hop.FromAmount);
            }
        }

        // Coins along ReconstructionPath match SelectedCoins as a multiset.
        var pathCoinsSortedDesc = result.ReconstructionPath
            .Select(h => h.CoinUsed)
            .OrderByDescending(c => c)
            .ToList();
        Assert.Equal(result.SelectedCoins, pathCoinsSortedDesc);
    }
}
