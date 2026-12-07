using System.Diagnostics;
using AlgoVision.Models;
using AlgoVision.Options;
using AlgoVision.Services;
using AlgoVision.Tests.TestHelpers;
using Microsoft.Extensions.Options;
using Xunit;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace AlgoVision.Tests;

/// <summary>
/// Comprehensive unit tests for <see cref="CoinChangeService"/> covering all 20+ required
/// functional, algorithmic, trace-replay, validation, and boundary scenarios.
/// </summary>
public sealed class CoinChangeServiceTests
{
    private static CoinChangeService CreateService(CoinChangeOptions? options = null) =>
        new(OptionsFactory.Create(options ?? new CoinChangeOptions()));

    // =========================================================================
    // Case 1: Classic amount 11, coins [1, 2, 5] -> min 3, selected [5, 5, 1]
    // =========================================================================

    [Fact]
    public void Case01_ClassicAmount11WithCoins125_ReturnsMin3AndSelected551()
    {
        var service = CreateService();

        CoinChangeResult parsedResult = service.ParseAndSolve("11", "1, 2, 5");
        CoinChangeResult directResult = service.Solve(new CoinChangeInput(11, [1, 2, 5]));

        foreach (CoinChangeResult result in new[] { parsedResult, directResult })
        {
            Assert.True(result.IsValid);
            Assert.True(result.IsSolvable);
            Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, result.Status);
            Assert.Equal("Optimal Solution Found", result.StatusLabel);
            Assert.Equal(11, result.TargetAmount);
            Assert.Equal([1, 2, 5], result.NormalizedDenominations);
            Assert.Equal(0, result.RemovedDuplicateCount);
            Assert.Equal(3, result.MinimumCoins);
            Assert.Equal([5, 5, 1], result.SelectedCoins);
            Assert.Equal(28, result.TotalSteps);
            Assert.Equal(28, result.Steps.Count);
            Assert.Equal(CoinChangeResult.DefaultTimeComplexity, result.TimeComplexity);
            Assert.Equal(CoinChangeResult.DefaultSpaceComplexity, result.SpaceComplexity);

            Assert.Collection(
                result.SelectedCoinCounts,
                first => { Assert.Equal(5, first.Coin); Assert.Equal(2, first.Count); },
                second => { Assert.Equal(1, second.Coin); Assert.Equal(1, second.Count); });

            Assert.Equal(
                new int?[] { 0, 1, 1, 2, 2, 1, 2, 2, 3, 3, 2, 3 },
                result.DpTable);

            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
        }
    }

    // =========================================================================
    // Case 2: Non-greedy amount 6, coins [1, 3, 4] -> min 2, selected [3, 3]
    // =========================================================================

    [Fact]
    public void Case02_NonGreedyAmount6WithCoins134_FindsOptimalTwoCoins3And3()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("6", "1, 3, 4");

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, result.Status);
        Assert.Equal(2, result.MinimumCoins);
        Assert.Equal([3, 3], result.SelectedCoins);
        Assert.Equal(new int?[] { 0, 1, 2, 1, 1, 2, 2 }, result.DpTable);
        Assert.Contains("3 + 3", result.SummaryMessage);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    [Fact]
    public void Case02b_NonCanonicalAmount63WithCoins1_5_10_21_25_BeatsGreedyWithThree21s()
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(63, [1, 5, 10, 21, 25]));

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(3, result.MinimumCoins);
        Assert.Equal([21, 21, 21], result.SelectedCoins);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 3: Impossible amount 7, coins [2, 4] -> NoSolution
    // =========================================================================

    [Fact]
    public void Case03_ImpossibleAmount7WithEvenCoins2And4_ReturnsNoSolution()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("7", "2, 4");

        Assert.True(result.IsValid);
        Assert.False(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusNoSolution, result.Status);
        Assert.Equal("No Solution Exists", result.StatusLabel);
        Assert.Null(result.MinimumCoins);
        Assert.Empty(result.SelectedCoins);
        Assert.Empty(result.SelectedCoinCounts);
        Assert.Empty(result.ReconstructionPath);
        Assert.Equal(new int?[] { 0, null, 1, null, 1, null, 2, null }, result.DpTable);
        Assert.Equal(new int?[] { null, null, 2, null, 4, null, 2, null }, result.CoinUsedTable);
        Assert.Contains(result.Steps, s => s.DecisionReason == AlgorithmStep.ReasonPredecessorUnreachable);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 4: Zero amount 0, coins [1, 2, 5] -> min 0, ZeroTarget
    // =========================================================================

    [Fact]
    public void Case04_ZeroTargetAmountWithCoins125_ReturnsZeroTargetBaseCase()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("0", "1, 2, 5");

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusZeroTarget, result.Status);
        Assert.Equal("Zero Target", result.StatusLabel);
        Assert.Equal(0, result.TargetAmount);
        Assert.Equal([1, 2, 5], result.NormalizedDenominations);
        Assert.Equal(0, result.MinimumCoins);
        Assert.Empty(result.SelectedCoins);
        Assert.Empty(result.SelectedCoinCounts);
        Assert.Empty(result.ReconstructionPath);
        Assert.Equal(new int?[] { 0 }, result.DpTable);
        Assert.Equal(new int?[] { null }, result.CoinUsedTable);
        Assert.Empty(result.Steps);
        Assert.Equal(0, result.TotalSteps);
        Assert.Equal(0, result.TotalUpdates);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 5: Single denomination (solvable & impossible)
    // =========================================================================

    [Fact]
    public void Case05a_SingleDenominationSolvable_Amount12WithCoin3_Returns4Coins()
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(12, [3]));

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, result.Status);
        Assert.Equal(4, result.MinimumCoins);
        Assert.Equal([3, 3, 3, 3], result.SelectedCoins);
        Assert.Equal(
            new int?[] { 0, null, null, 1, null, null, 2, null, null, 3, null, null, 4 },
            result.DpTable);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    [Fact]
    public void Case05b_SingleDenominationExactMatch_Amount5WithCoin5_Returns1CoinWithSingularSummary()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("5", "5");

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(1, result.MinimumCoins);
        Assert.Equal([5], result.SelectedCoins);
        Assert.Contains("minimum 1 coin required", result.SummaryMessage);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    [Fact]
    public void Case05c_SingleDenominationImpossible_Amount10WithCoin3_ReturnsNoSolution()
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(10, [3]));

        Assert.True(result.IsValid);
        Assert.False(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusNoSolution, result.Status);
        Assert.Null(result.MinimumCoins);
        Assert.Empty(result.SelectedCoins);
        Assert.Equal(
            new int?[] { 0, null, null, 1, null, null, 2, null, null, 3, null },
            result.DpTable);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 6: Duplicate denominations
    // =========================================================================

    [Fact]
    public void Case06a_DuplicateDenominations_DeduplicatesAndTracksRemovedCount()
    {
        var service = CreateService();

        CoinChangeResult parsedResult = service.ParseAndSolve("11", "5, 1, 5, 2, 1");
        CoinChangeResult directResult = service.Solve(new CoinChangeInput(11, [5, 1, 5, 2, 1]));

        foreach (CoinChangeResult result in new[] { parsedResult, directResult })
        {
            Assert.True(result.IsValid);
            Assert.True(result.IsSolvable);
            Assert.Equal([1, 2, 5], result.NormalizedDenominations);
            Assert.Equal(2, result.RemovedDuplicateCount);
            Assert.Equal(3, result.MinimumCoins);
            Assert.Equal([5, 5, 1], result.SelectedCoins);

            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
        }
    }

    [Fact]
    public void Case06b_DuplicatesExceedingRawMaxDenominations_AcceptedWhenUniqueCountWithinLimit()
    {
        var service = CreateService();
        // 25 raw entries, only 3 unique denominations (<= default MaxDenominations = 20).
        int[] rawCoins = Enumerable.Repeat(new[] { 1, 2, 5 }, 8).SelectMany(x => x).Append(5).ToArray();
        string rawInput = string.Join(", ", rawCoins);

        CoinChangeResult parsed = service.ParseAndSolve("11", rawInput);
        CoinChangeResult direct = service.Solve(new CoinChangeInput(11, rawCoins));

        foreach (CoinChangeResult result in new[] { parsed, direct })
        {
            Assert.True(result.IsValid);
            Assert.Equal([1, 2, 5], result.NormalizedDenominations);
            Assert.Equal(22, result.RemovedDuplicateCount);
            Assert.Equal(3, result.MinimumCoins);
            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
        }
    }

    // =========================================================================
    // Case 7: Unsorted denominations -> sorted ascending & deterministic
    // =========================================================================

    [Fact]
    public void Case07_UnsortedDenominations_NormalizedAscendingWithIdenticalDeterministicTrace()
    {
        var service = CreateService();

        CoinChangeResult canonical = service.ParseAndSolve("11", "1, 2, 5");
        CoinChangeResult reversed = service.ParseAndSolve("11", "5, 2, 1");
        CoinChangeResult shuffled = service.ParseAndSolve("11", "5, 1, 2");
        CoinChangeResult directShuffled = service.Solve(new CoinChangeInput(11, [2, 5, 1]));

        foreach (CoinChangeResult candidate in new[] { reversed, shuffled, directShuffled })
        {
            Assert.True(candidate.IsValid);
            Assert.Equal([1, 2, 5], candidate.NormalizedDenominations);
            Assert.Equal(canonical.MinimumCoins, candidate.MinimumCoins);
            Assert.Equal(canonical.SelectedCoins, candidate.SelectedCoins);
            Assert.Equal(canonical.DpTable, candidate.DpTable);
            Assert.Equal(canonical.CoinUsedTable, candidate.CoinUsedTable);
            Assert.Equal(canonical.TotalSteps, candidate.TotalSteps);
            Assert.Equal(canonical.TotalUpdates, candidate.TotalUpdates);

            for (int i = 0; i < canonical.Steps.Count; i++)
            {
                Assert.Equal(canonical.Steps[i].AmountBeingCalculated, candidate.Steps[i].AmountBeingCalculated);
                Assert.Equal(canonical.Steps[i].CoinBeingTried, candidate.Steps[i].CoinBeingTried);
                Assert.Equal(canonical.Steps[i].BestValueAfter, candidate.Steps[i].BestValueAfter);
                Assert.Equal(canonical.Steps[i].CoinUsedAfter, candidate.Steps[i].CoinUsedAfter);
                Assert.Equal(canonical.Steps[i].DecisionReason, candidate.Steps[i].DecisionReason);
            }

            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(candidate);
        }
    }

    // =========================================================================
    // Case 8: Multiple optimal combinations -> optimal, valid, deterministic
    // =========================================================================

    [Theory]
    [InlineData(10, new[] { 2, 3, 5 }, 2)]
    [InlineData(8, new[] { 1, 3, 4, 5 }, 2)]   // Both 4+4 and 5+3 achieve 2 coins
    [InlineData(12, new[] { 1, 4, 6, 8 }, 2)]  // Both 6+6 and 8+4 achieve 2 coins
    public void Case08_MultipleOptimalCombinations_ProducesValidOptimalAndDeterministicResult(
        int targetAmount,
        int[] denominations,
        int expectedMinimumCoins)
    {
        var service = CreateService();

        CoinChangeResult run1 = service.Solve(new CoinChangeInput(targetAmount, denominations));
        CoinChangeResult run2 = service.Solve(new CoinChangeInput(targetAmount, denominations.Reverse().ToArray()));

        Assert.True(run1.IsValid);
        Assert.True(run1.IsSolvable);
        Assert.Equal(expectedMinimumCoins, run1.MinimumCoins);
        Assert.Equal(targetAmount, run1.SelectedCoins.Sum());
        Assert.Equal(expectedMinimumCoins, run1.SelectedCoins.Count);
        Assert.Contains(run1.Steps, s => s.DecisionReason == AlgorithmStep.ReasonTieKeptExisting);

        // Deterministic across repeated calls and reversed denomination order.
        Assert.Equal(run1.MinimumCoins, run2.MinimumCoins);
        Assert.Equal(run1.SelectedCoins, run2.SelectedCoins);
        Assert.Equal(run1.DpTable, run2.DpTable);
        Assert.Equal(run1.CoinUsedTable, run2.CoinUsedTable);
        Assert.Equal(
            run1.ReconstructionPath.Select(h => (h.FromAmount, h.CoinUsed, h.ToAmount)),
            run2.ReconstructionPath.Select(h => (h.FromAmount, h.CoinUsed, h.ToAmount)));

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(run1);
        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(run2);
    }

    // =========================================================================
    // Case 9: Empty denominations (positive target invalid, zero target valid)
    // =========================================================================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Case09a_EmptyDenominationsWithPositiveTarget_ReturnsInvalidInputError(string? denominationsInput)
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("11", denominationsInput);

        Assert.False(parsed.IsValid);
        Assert.False(parsed.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, parsed.Status);
        Assert.Null(parsed.MinimumCoins);
        Assert.Contains(
            parsed.ValidationErrors,
            e => e.Field == "denominations" &&
                 e.Message == "Please enter at least one denomination for a positive target.");
    }

    [Fact]
    public void Case09b_EmptyOrNullDenominationsWithPositiveTarget_DirectSolve_ReturnsInvalidInputError()
    {
        var service = CreateService();

        CoinChangeResult emptyResult = service.Solve(new CoinChangeInput(11, Array.Empty<int>()));
        CoinChangeResult nullDenomResult = service.Solve(new CoinChangeInput(11, null));

        foreach (CoinChangeResult result in new[] { emptyResult, nullDenomResult })
        {
            Assert.False(result.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
            Assert.Contains(
                result.ValidationErrors,
                e => e.Field == "denominations" &&
                     e.Message == "Please enter at least one denomination for a positive target.");
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Case09c_EmptyDenominationsWithZeroTarget_IsValidWithZeroCoins(string? denominationsInput)
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("0", denominationsInput);
        CoinChangeResult direct = service.Solve(new CoinChangeInput(0, Array.Empty<int>()));

        foreach (CoinChangeResult result in new[] { parsed, direct })
        {
            Assert.True(result.IsValid);
            Assert.True(result.IsSolvable);
            Assert.Equal(CoinChangeResult.StatusZeroTarget, result.Status);
            Assert.Equal(0, result.MinimumCoins);
            Assert.Empty(result.NormalizedDenominations);
            Assert.Empty(result.SelectedCoins);
            Assert.Equal(new int?[] { 0 }, result.DpTable);
            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
        }
    }

    // =========================================================================
    // Case 10: Zero denomination
    // =========================================================================

    [Fact]
    public void Case10_ZeroDenomination_RejectedForBothParseAndSolveAndZeroTarget()
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("11", "0, 1, 2");
        CoinChangeResult direct = service.Solve(new CoinChangeInput(11, [0, 1, 2]));
        CoinChangeResult zeroTargetWithZeroCoin = service.ParseAndSolve("0", "0, 1, 2");

        foreach (CoinChangeResult result in new[] { parsed, direct, zeroTargetWithZeroCoin })
        {
            Assert.False(result.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
            Assert.Contains(
                result.ValidationErrors,
                e => e.Field == "denominations" &&
                     e.Message == "Coin denominations must be positive integers.");
        }
    }

    // =========================================================================
    // Case 11: Negative denomination
    // =========================================================================

    [Fact]
    public void Case11_NegativeDenomination_RejectedForBothParseAndSolve()
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("10", "-2, 5");
        CoinChangeResult direct = service.Solve(new CoinChangeInput(10, [-2, 5]));

        foreach (CoinChangeResult result in new[] { parsed, direct })
        {
            Assert.False(result.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
            Assert.Contains(
                result.ValidationErrors,
                e => e.Field == "denominations" &&
                     e.Message == "Coin denominations must be positive integers.");
        }
    }

    // =========================================================================
    // Case 12: Negative amount
    // =========================================================================

    [Fact]
    public void Case12_NegativeTargetAmount_RejectedForBothParseAndSolve()
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("-5", "1, 2, 5");
        CoinChangeResult direct = service.Solve(new CoinChangeInput(-5, [1, 2, 5]));

        foreach (CoinChangeResult result in new[] { parsed, direct })
        {
            Assert.False(result.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
            Assert.Contains(
                result.ValidationErrors,
                e => e.Field == "targetAmount" &&
                     e.Message == "Target amount cannot be negative.");
        }
    }

    // =========================================================================
    // Case 13: Amount below all denominations
    // =========================================================================

    [Fact]
    public void Case13_AmountBelowAllDenominations_ReturnsImpossibleWithZeroStepsAndNullEntries()
    {
        var service = CreateService();

        CoinChangeResult parsed = service.ParseAndSolve("3", "5, 10");
        CoinChangeResult direct = service.Solve(new CoinChangeInput(3, [5, 10]));

        foreach (CoinChangeResult result in new[] { parsed, direct })
        {
            Assert.True(result.IsValid);
            Assert.False(result.IsSolvable);
            Assert.Equal(CoinChangeResult.StatusNoSolution, result.Status);
            Assert.Null(result.MinimumCoins);
            Assert.Empty(result.SelectedCoins);
            Assert.Empty(result.Steps);
            Assert.Equal(0, result.TotalSteps);
            Assert.Equal(0, result.TotalUpdates);
            Assert.Equal(new int?[] { 0, null, null, null }, result.DpTable);
            Assert.Equal(new int?[] { null, null, null, null }, result.CoinUsedTable);

            CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
        }
    }

    // =========================================================================
    // Case 14: Large supported amount (500 / [1, 5, 10, 21, 25])
    // =========================================================================

    [Fact]
    public void Case14_LargeSupportedAmount500_ExecutesFastWithExactOptimalSolutionAndValidTrace()
    {
        var service = CreateService();

        var sw = Stopwatch.StartNew();
        CoinChangeResult result = service.ParseAndSolve("500", "1, 5, 10, 21, 25");
        sw.Stop();

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, result.Status);
        Assert.Equal(20, result.MinimumCoins);
        Assert.Equal(Enumerable.Repeat(25, 20), result.SelectedCoins);
        Assert.Equal(501, result.DpTable.Count);
        Assert.True(sw.ElapsedMilliseconds < 2000, $"Expected fast execution (<2000ms), took {sw.ElapsedMilliseconds}ms.");

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 15: Correct reconstruction invariants
    // =========================================================================

    [Theory]
    [InlineData(11, new[] { 1, 2, 5 })]
    [InlineData(6, new[] { 1, 3, 4 })]
    [InlineData(27, new[] { 2, 5, 7 })]
    [InlineData(63, new[] { 1, 5, 10, 21, 25 })]
    [InlineData(99, new[] { 1, 7, 13, 29 })]
    public void Case15_ReconstructionPathAndSelectedCoins_SatisfyAllMathematicalInvariants(
        int targetAmount,
        int[] denominations)
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(targetAmount, denominations));

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(targetAmount, result.SelectedCoins.Sum());
        Assert.Equal(result.MinimumCoins, result.SelectedCoins.Count);
        Assert.All(result.SelectedCoins, coin => Assert.Contains(coin, result.NormalizedDenominations));

        Assert.Equal(targetAmount, result.ReconstructionPath[0].FromAmount);
        Assert.Equal(0, result.ReconstructionPath[^1].ToAmount);
        Assert.Equal(result.MinimumCoins, result.ReconstructionPath.Count);

        CoinChangeTraceVerifier.VerifyReconstructionInvariants(result);
    }

    // =========================================================================
    // Case 16: Full DP table correctness across multiple inputs
    // =========================================================================

    [Fact]
    public void Case16_DpTableCorrectness_MatchesHandVerifiedExactTables()
    {
        var service = CreateService();

        // 15 / [3, 5, 7]
        CoinChangeResult r1 = service.Solve(new CoinChangeInput(15, [3, 5, 7]));
        Assert.Equal(
            new int?[]
            {
                0,    // 0
                null, // 1
                null, // 2
                1,    // 3 = 3
                null, // 4
                1,    // 5 = 5
                2,    // 6 = 3+3
                1,    // 7 = 7
                2,    // 8 = 3+5
                3,    // 9 = 3+3+3
                2,    // 10 = 5+5 or 3+7
                3,    // 11 = 3+3+5
                2,    // 12 = 5+7
                3,    // 13 = 3+3+7 or 3+5+5
                2,    // 14 = 7+7
                3     // 15 = 5+5+5 or 3+5+7
            },
            r1.DpTable);
        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(r1);

        // 14 / [2, 5, 9]
        CoinChangeResult r2 = service.Solve(new CoinChangeInput(14, [2, 5, 9]));
        Assert.Equal(
            new int?[]
            {
                0,    // 0
                null, // 1
                1,    // 2
                null, // 3
                2,    // 4 = 2+2
                1,    // 5 = 5
                3,    // 6 = 2+2+2
                2,    // 7 = 2+5
                4,    // 8 = 2+2+2+2
                1,    // 9 = 9
                2,    // 10 = 5+5
                2,    // 11 = 2+9
                3,    // 12 = 2+5+5
                3,    // 13 = 2+2+9
                2     // 14 = 5+9
            },
            r2.DpTable);
        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(r2);
    }

    // =========================================================================
    // Case 17: Execution trace correctness (all 4 decision reasons + arithmetic)
    // =========================================================================

    [Fact]
    public void Case17_ExecutionTrace_CoversAllFourDecisionReasonsWithExactStepArithmetic()
    {
        var service = CreateService();

        // Amount 12 with coins [2, 3, 5] exercises:
        // - Improved (e.g. amount 2 coin 2: 0+1=1)
        // - PredecessorUnreachable (e.g. amount 3 coin 2: pred dp[1] = null)
        // - TieKeptExisting (e.g. amount 8 coin 5: dp[3]+1 = 2 ties dp[8] from 3+5 vs 2+3+3? Let's verify 12/[2,3,5]:
        //   amount 5 coin 3 -> dp[2]+1=2, coin 5 -> dp[0]+1=1 (Improved)
        //   amount 6 coin 2 -> dp[4]+1=3, coin 3 -> dp[3]+1=2 (Improved)
        //   amount 7 coin 2 -> dp[5]+1=2, coin 3 -> dp[4]+1=3 (NotBetter), coin 5 -> dp[2]+1=2 (TieKeptExisting)!)
        CoinChangeResult result = service.Solve(new CoinChangeInput(12, [2, 3, 5]));

        Assert.True(result.IsValid);
        Assert.Contains(result.Steps, s => s.DecisionReason == AlgorithmStep.ReasonImproved);
        Assert.Contains(result.Steps, s => s.DecisionReason == AlgorithmStep.ReasonNotBetter);
        Assert.Contains(result.Steps, s => s.DecisionReason == AlgorithmStep.ReasonTieKeptExisting);
        Assert.Contains(result.Steps, s => s.DecisionReason == AlgorithmStep.ReasonPredecessorUnreachable);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 18: Initial visualization state
    // =========================================================================

    [Fact]
    public void Case18_InitialVisualizationState_StartsAtBaseCaseAndStepIndexOne()
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(6, [2, 3]));

        Assert.True(result.IsValid);
        Assert.Equal(0, result.DpTable[0]);
        Assert.Null(result.CoinUsedTable[0]);
        Assert.NotEmpty(result.Steps);

        // First step must be StepIndex == 1, evaluating smallest coin (2) at amount 2,
        // observing initial state dp[0] = 0 and dp[2] = null before update.
        AlgorithmStep firstStep = result.Steps[0];
        Assert.Equal(1, firstStep.StepIndex);
        Assert.Equal(2, firstStep.AmountBeingCalculated);
        Assert.Equal(2, firstStep.CoinBeingTried);
        Assert.Equal(0, firstStep.PredecessorAmount);
        Assert.Equal(0, firstStep.PredecessorValue);
        Assert.Equal(1, firstStep.CandidateValue);
        Assert.Null(firstStep.BestValueBefore);
        Assert.Null(firstStep.CoinUsedBefore);
        Assert.Equal(1, firstStep.BestValueAfter);
        Assert.Equal(2, firstStep.CoinUsedAfter);
        Assert.True(firstStep.WasUpdated);
        Assert.Equal(AlgorithmStep.ReasonImproved, firstStep.DecisionReason);

        // Amount 1 was never reachable and had no coins <= 1; stays null.
        Assert.Null(result.DpTable[1]);
        Assert.Null(result.CoinUsedTable[1]);

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 19: Final visualization state & lossless forward/backward replay
    // =========================================================================

    [Theory]
    [InlineData(0, new[] { 1, 2, 5 })]
    [InlineData(6, new[] { 1, 3, 4 })]
    [InlineData(7, new[] { 2, 4 })]
    [InlineData(11, new[] { 1, 2, 5 })]
    [InlineData(3, new[] { 5, 10 })]
    [InlineData(47, new[] { 3, 7, 11, 19 })]
    public void Case19_ForwardAndBackwardReplay_MatchesBackendTablesAndRestoresInitialState100Percent(
        int targetAmount,
        int[] denominations)
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(new CoinChangeInput(targetAmount, denominations));

        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    // =========================================================================
    // Case 20: Input limit enforcement, custom options, and invalid formats
    // =========================================================================

    [Fact]
    public void Case20a_DefaultMaxAmountLimit_500AcceptedAnd501Rejected()
    {
        var service = CreateService();

        CoinChangeResult parsed500 = service.ParseAndSolve("500", "1, 5, 10");
        CoinChangeResult direct500 = service.Solve(new CoinChangeInput(500, [1, 5, 10]));
        Assert.True(parsed500.IsValid);
        Assert.True(direct500.IsValid);

        CoinChangeResult parsed501 = service.ParseAndSolve("501", "1, 5, 10");
        CoinChangeResult direct501 = service.Solve(new CoinChangeInput(501, [1, 5, 10]));
        foreach (CoinChangeResult rejected in new[] { parsed501, direct501 })
        {
            Assert.False(rejected.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
            Assert.Contains(
                rejected.ValidationErrors,
                e => e.Field == "targetAmount" &&
                     e.Message == "The maximum supported target amount (500) has been exceeded.");
        }
    }

    [Fact]
    public void Case20b_DefaultMaxDenominationsLimit_20AcceptedAnd21Rejected()
    {
        var service = CreateService();

        int[] coins20 = Enumerable.Range(1, 20).ToArray();
        int[] coins21 = Enumerable.Range(1, 21).ToArray();

        CoinChangeResult parsed20 = service.ParseAndSolve("25", string.Join(", ", coins20));
        CoinChangeResult direct20 = service.Solve(new CoinChangeInput(25, coins20));
        Assert.True(parsed20.IsValid);
        Assert.True(direct20.IsValid);

        CoinChangeResult parsed21 = service.ParseAndSolve("25", string.Join(", ", coins21));
        CoinChangeResult direct21 = service.Solve(new CoinChangeInput(25, coins21));
        foreach (CoinChangeResult rejected in new[] { parsed21, direct21 })
        {
            Assert.False(rejected.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
            Assert.Contains(
                rejected.ValidationErrors,
                e => e.Field == "denominations" &&
                     e.Message == "A maximum of 20 unique coin denominations is supported.");
        }
    }

    [Fact]
    public void Case20c_DefaultMaxDenominationValueLimit_1000000AcceptedAnd1000001Rejected()
    {
        var service = CreateService();

        CoinChangeResult parsedOk = service.ParseAndSolve("10", "1, 1000000");
        CoinChangeResult directOk = service.Solve(new CoinChangeInput(10, [1, 1_000_000]));
        Assert.True(parsedOk.IsValid);
        Assert.True(directOk.IsValid);

        CoinChangeResult parsedTooBig = service.ParseAndSolve("10", "1, 1000001");
        CoinChangeResult directTooBig = service.Solve(new CoinChangeInput(10, [1, 1_000_001]));
        foreach (CoinChangeResult rejected in new[] { parsedTooBig, directTooBig })
        {
            Assert.False(rejected.IsValid);
            Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
            Assert.Contains(
                rejected.ValidationErrors,
                e => e.Field == "denominations" &&
                     e.Message == "Coin denominations cannot exceed 1000000.");
        }
    }

    [Fact]
    public void Case20d_CustomCoinChangeOptions_AreRespectedForBothParseAndSolve()
    {
        var service = CreateService(new CoinChangeOptions
        {
            MaxAmount = 50,
            MaxDenominations = 3,
            MaxDenominationValue = 100
        });

        // Within custom bounds -> accepted
        Assert.True(service.ParseAndSolve("50", "1, 10, 100").IsValid);
        Assert.True(service.Solve(new CoinChangeInput(50, [1, 10, 100])).IsValid);

        // Exceeding custom MaxAmount (51 > 50) -> rejected
        CoinChangeResult amountExceeded = service.ParseAndSolve("51", "1, 10");
        Assert.False(amountExceeded.IsValid);
        Assert.Contains(amountExceeded.ValidationErrors, e => e.Message.Contains("50"));

        CoinChangeResult directAmountExceeded = service.Solve(new CoinChangeInput(51, [1, 10]));
        Assert.False(directAmountExceeded.IsValid);
        Assert.Contains(directAmountExceeded.ValidationErrors, e => e.Message.Contains("50"));

        // Exceeding custom MaxDenominations (4 > 3) -> rejected
        CoinChangeResult countExceeded = service.ParseAndSolve("10", "1, 2, 5, 10");
        Assert.False(countExceeded.IsValid);
        Assert.Contains(countExceeded.ValidationErrors, e => e.Message.Contains("3"));

        CoinChangeResult directCountExceeded = service.Solve(new CoinChangeInput(10, [1, 2, 5, 10]));
        Assert.False(directCountExceeded.IsValid);
        Assert.Contains(directCountExceeded.ValidationErrors, e => e.Message.Contains("3"));

        // Exceeding custom MaxDenominationValue (101 > 100) -> rejected
        CoinChangeResult valueExceeded = service.ParseAndSolve("10", "1, 101");
        Assert.False(valueExceeded.IsValid);
        Assert.Contains(valueExceeded.ValidationErrors, e => e.Message.Contains("100"));

        CoinChangeResult directValueExceeded = service.Solve(new CoinChangeInput(10, [1, 101]));
        Assert.False(directValueExceeded.IsValid);
        Assert.Contains(directValueExceeded.ValidationErrors, e => e.Message.Contains("100"));
    }

    [Theory]
    [InlineData(null, "1, 2, 5", "targetAmount")]
    [InlineData("", "1, 2, 5", "targetAmount")]
    [InlineData("   ", "1, 2, 5", "targetAmount")]
    [InlineData("abc", "1, 2, 5", "targetAmount")]
    [InlineData("3.14", "1, 2, 5", "targetAmount")]
    [InlineData("999999999999999999", "1, 2, 5", "targetAmount")]
    [InlineData("11", "abc", "denominations")]
    [InlineData("11", "1,,5", "denominations")]
    [InlineData("11", ",1,5", "denominations")]
    [InlineData("11", "1,5,", "denominations")]
    [InlineData("11", "1, 2.5, 5", "denominations")]
    [InlineData("11", "999999999999999999", "denominations")]
    [InlineData("11", "1, abc, 5", "denominations")]
    public void Case20e_InvalidStringFormats_RejectedCleanlyWithoutThrowing(
        string? targetAmountInput,
        string? denominationsInput,
        string expectedErrorField)
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve(targetAmountInput, denominationsInput);

        Assert.False(result.IsValid);
        Assert.False(result.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
        Assert.Null(result.MinimumCoins);
        Assert.Empty(result.DpTable);
        Assert.Empty(result.Steps);
        Assert.Contains(result.ValidationErrors, e => e.Field == expectedErrorField && !string.IsNullOrWhiteSpace(e.Message));
    }

    [Fact]
    public void Case20f_NullCoinChangeInput_ReturnsCleanInvalidResult()
    {
        var service = CreateService();

        CoinChangeResult result = service.Solve(null!);

        Assert.False(result.IsValid);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, result.Status);
        Assert.Single(result.ValidationErrors);
        Assert.Equal("input", result.ValidationErrors[0].Field);
        Assert.Equal("Coin change input cannot be null.", result.ValidationErrors[0].Message);
    }

    [Fact]
    public void Case20g_SimultaneousTargetAndDenominationErrors_CollectsAllIssuesWithSummary()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("-10", "0, abc");

        Assert.False(result.IsValid);
        Assert.True(result.ValidationErrors.Count >= 3);
        Assert.Contains(result.ValidationErrors, e => e.Field == "targetAmount");
        Assert.Contains(result.ValidationErrors, e => e.Field == "denominations");
        Assert.Equal("Please review and correct the highlighted validation errors.", result.SummaryMessage);
    }

    [Fact]
    public void Case20h_NullOptionsDependency_FallsBackToDefaultsSafely()
    {
        var service = new CoinChangeService(null!);

        CoinChangeResult result = service.ParseAndSolve("11", "1, 2, 5");

        Assert.True(result.IsValid);
        Assert.Equal(3, result.MinimumCoins);
        Assert.Equal([5, 5, 1], result.SelectedCoins);
    }

    [Fact]
    public void Case20i_WhitespacePaddedInputs_ParsedAndNormalizedCleanly()
    {
        var service = CreateService();

        CoinChangeResult result = service.ParseAndSolve("  11  ", "  5 ,  1 , 2  ");

        Assert.True(result.IsValid);
        Assert.True(result.IsSolvable);
        Assert.Equal(11, result.TargetAmount);
        Assert.Equal([1, 2, 5], result.NormalizedDenominations);
        Assert.Equal(3, result.MinimumCoins);
        Assert.Equal([5, 5, 1], result.SelectedCoins);
        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    [Fact]
    public void Case20j_ExtremeInt32Boundaries_DirectSolve_RejectedWithoutOverflow()
    {
        var service = CreateService();

        CoinChangeResult minTarget = service.Solve(new CoinChangeInput(int.MinValue, [1, 2]));
        CoinChangeResult maxTarget = service.Solve(new CoinChangeInput(int.MaxValue, [1, 2]));
        CoinChangeResult minCoin = service.Solve(new CoinChangeInput(10, [int.MinValue, 2]));
        CoinChangeResult maxCoin = service.Solve(new CoinChangeInput(10, [int.MaxValue, 2]));

        Assert.False(minTarget.IsValid);
        Assert.Contains(minTarget.ValidationErrors, e => e.Field == "targetAmount");

        Assert.False(maxTarget.IsValid);
        Assert.Contains(maxTarget.ValidationErrors, e => e.Field == "targetAmount");

        Assert.False(minCoin.IsValid);
        Assert.Contains(minCoin.ValidationErrors, e => e.Field == "denominations");

        Assert.False(maxCoin.IsValid);
        Assert.Contains(maxCoin.ValidationErrors, e => e.Field == "denominations");
    }

    [Fact]
    public void Case20k_RawTargetInputLengthGuard_64CharsAcceptedAnd65CharsRejected()
    {
        var service = CreateService();

        // 63 leading zeros + "5" = 64 trimmed chars (at limit) -> accepted and parsed as 5.
        string validAtLimit = new string('0', 63) + "5";
        Assert.Equal(64, validAtLimit.Length);
        CoinChangeResult accepted = service.ParseAndSolve(validAtLimit, "1, 5");
        Assert.True(accepted.IsValid);
        Assert.Equal(5, accepted.TargetAmount);
        Assert.Equal(1, accepted.MinimumCoins);

        // 64 leading zeros + "5" = 65 trimmed chars (exceeds 64-char raw target guard) -> rejected.
        string invalidOverLimit = new string('0', 64) + "5";
        Assert.Equal(65, invalidOverLimit.Length);
        CoinChangeResult rejected = service.ParseAndSolve(invalidOverLimit, "1, 5");
        Assert.False(rejected.IsValid);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
        Assert.Contains(
            rejected.ValidationErrors,
            e => e.Field == "targetAmount" && e.Message == "Please enter a valid target amount.");
    }

    [Fact]
    public void Case20l_RawDenominationsInputLengthGuard_1000CharsAcceptedAnd1001CharsRejected()
    {
        var service = CreateService();

        // Exactly 1000 characters (within limit) -> accepted.
        string validAt1000 = "1, 2, 5" + new string(' ', 1000 - 7);
        Assert.Equal(1000, validAt1000.Length);
        CoinChangeResult accepted = service.ParseAndSolve("11", validAt1000);
        Assert.True(accepted.IsValid);
        Assert.Equal(3, accepted.MinimumCoins);
        Assert.Equal([5, 5, 1], accepted.SelectedCoins);

        // 1001 characters (exceeds 1000-char raw denominations guard) -> rejected.
        string invalidAt1001 = "1, 2, 5" + new string(' ', 1001 - 7);
        Assert.Equal(1001, invalidAt1001.Length);
        CoinChangeResult rejected = service.ParseAndSolve("11", invalidAt1001);
        Assert.False(rejected.IsValid);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
        Assert.Contains(
            rejected.ValidationErrors,
            e => e.Field == "denominations" &&
                 e.Message == "Coin denominations input cannot exceed 1000 characters.");
    }

    [Fact]
    public void Case20m_RawDenominationTokensGuard_200TokensAcceptedAnd201TokensRejected()
    {
        var service = CreateService();

        // Exactly 200 raw tokens (length 399 <= 1000, 1 unique coin <= 20) -> accepted.
        string valid200Tokens = string.Join(",", Enumerable.Repeat("1", 200));
        CoinChangeResult accepted = service.ParseAndSolve("5", valid200Tokens);
        Assert.True(accepted.IsValid);
        Assert.Equal([1], accepted.NormalizedDenominations);
        Assert.Equal(199, accepted.RemovedDuplicateCount);
        Assert.Equal(5, accepted.MinimumCoins);

        // 201 raw tokens (length 401 <= 1000, exceeds 200-token guard) -> rejected.
        string invalid201Tokens = string.Join(",", Enumerable.Repeat("1", 201));
        CoinChangeResult rejected = service.ParseAndSolve("5", invalid201Tokens);
        Assert.False(rejected.IsValid);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, rejected.Status);
        Assert.Contains(
            rejected.ValidationErrors,
            e => e.Field == "denominations" &&
                 e.Message == "Too many denomination entries supplied (maximum 200 raw entries).");
    }
}
