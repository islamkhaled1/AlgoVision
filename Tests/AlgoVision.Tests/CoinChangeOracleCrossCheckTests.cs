using AlgoVision.Models;
using AlgoVision.Options;
using AlgoVision.Services;
using AlgoVision.Tests.TestHelpers;
using Xunit;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace AlgoVision.Tests;

/// <summary>
/// Independent oracle cross-check suite validating <see cref="CoinChangeService"/> against an
/// independent Breadth-First Search (BFS) shortest-path solver (and small brute-force DFS check)
/// across exhaustive canonical/non-canonical coin sets and a deterministic pseudo-random battery.
/// </summary>
public sealed class CoinChangeOracleCrossCheckTests
{
    private readonly CoinChangeService _service = new(OptionsFactory.Create(new CoinChangeOptions()));

    /// <summary>
    /// Completely independent unweighted Breadth-First Search shortest-path oracle.
    /// Explores amounts 0..targetAmount level-by-level starting from 0 (distance 0);
    /// the first discovery of any amount x gives the provably minimum coin count.
    /// </summary>
    private static int?[] ComputeBfsShortestPaths(int targetAmount, IReadOnlyList<int> coins)
    {
        var dist = new int?[targetAmount + 1];
        dist[0] = 0;

        var uniquePositiveCoins = coins.Where(c => c > 0).Distinct().ToArray();
        var queue = new Queue<int>();
        queue.Enqueue(0);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            int nextDistance = dist[current]!.Value + 1;

            foreach (int coin in uniquePositiveCoins)
            {
                long next = (long)current + coin;
                if (next <= targetAmount && !dist[(int)next].HasValue)
                {
                    dist[(int)next] = nextDistance;
                    queue.Enqueue((int)next);
                }
            }
        }

        return dist;
    }

    /// <summary>
    /// Independent exhaustive brute-force backtracking solver (no DP table, no BFS) for tiny amounts
    /// to independently corroborate the BFS oracle and production solver.
    /// </summary>
    private static int? ComputeBruteForceMinimum(int remaining, int[] coins, int startIndex)
    {
        if (remaining == 0)
        {
            return 0;
        }

        if (remaining < 0 || startIndex >= coins.Length)
        {
            return null;
        }

        int? best = null;
        int coin = coins[startIndex];
        int maxCount = remaining / coin;

        for (int count = 0; count <= maxCount; count++)
        {
            int? sub = ComputeBruteForceMinimum(remaining - (count * coin), coins, startIndex + 1);
            if (sub.HasValue)
            {
                int total = count + sub.Value;
                if (!best.HasValue || total < best.Value)
                {
                    best = total;
                }
            }
        }

        return best;
    }

    private void AssertMatchesBfsOracleAndAllInvariants(int targetAmount, IReadOnlyList<int> rawCoins, bool viaParseAndSolve = false)
    {
        int?[] oracleDistances = ComputeBfsShortestPaths(targetAmount, rawCoins);

        CoinChangeResult result = viaParseAndSolve
            ? _service.ParseAndSolve(targetAmount.ToString(), string.Join(", ", rawCoins))
            : _service.Solve(new CoinChangeInput(targetAmount, rawCoins));

        Assert.True(result.IsValid);

        // 1. Reachability and optimal coin count match BFS oracle exactly.
        int? expectedTargetMin = oracleDistances[targetAmount];
        Assert.Equal(expectedTargetMin.HasValue, result.IsSolvable);
        Assert.Equal(expectedTargetMin, result.MinimumCoins);

        // 2. Every single DP table entry 0..A matches BFS shortest path distance.
        Assert.Equal(targetAmount + 1, result.DpTable.Count);
        for (int amount = 0; amount <= targetAmount; amount++)
        {
            Assert.Equal(oracleDistances[amount], result.DpTable[amount]);

            // Unreachable states must remain null in both dpTable and coinUsedTable.
            if (!oracleDistances[amount].HasValue)
            {
                Assert.Null(result.DpTable[amount]);
                Assert.Null(result.CoinUsedTable[amount]);
            }
        }

        // 3. Full reconstruction + forward/backward trace replay invariants.
        CoinChangeTraceVerifier.VerifyAllValidResultInvariants(result);
    }

    public static TheoryData<string, int[]> CanonicalAndNonCanonicalCoinSets => new()
    {
        { "Non-greedy [1, 3, 4]", new[] { 1, 3, 4 } },
        { "Gaps [2, 5, 7]", new[] { 2, 5, 7 } },
        { "Multiples of 3 [3, 6, 9]", new[] { 3, 6, 9 } },
        { "Non-canonical US+21 [1, 5, 10, 21, 25]", new[] { 1, 5, 10, 21, 25 } },
        { "Coprime non-trivial [4, 7, 11]", new[] { 4, 7, 11 } },
        { "Primes [2, 3, 7, 13]", new[] { 2, 3, 7, 13 } },
        { "Classic [1, 2, 5]", new[] { 1, 2, 5 } },
        { "Multiples of 5 [5, 10, 25]", new[] { 5, 10, 25 } },
        { "McNugget numbers [6, 9, 20]", new[] { 6, 9, 20 } }
    };

    [Theory]
    [MemberData(nameof(CanonicalAndNonCanonicalCoinSets))]
    public void ExhaustiveCrossCheck_DiverseCoinSetsForAllAmounts0To40_MatchesBfsOracleAndAllInvariants(
        string description,
        int[] coins)
    {
        Assert.False(string.IsNullOrWhiteSpace(description));

        for (int amount = 0; amount <= 40; amount++)
        {
            AssertMatchesBfsOracleAndAllInvariants(amount, coins);
        }
    }

    [Fact]
    public void ExhaustiveCrossCheck_SingleDenominationSets1To10ForAmounts0To25_MatchesBfsOracle()
    {
        for (int coin = 1; coin <= 10; coin++)
        {
            for (int amount = 0; amount <= 25; amount++)
            {
                AssertMatchesBfsOracleAndAllInvariants(amount, [coin]);
            }
        }
    }

    [Fact]
    public void DeterministicRandomBattery_120RandomCasesAmounts0To35_MatchesBfsOracleAndAllInvariants()
    {
        var rng = new Random(20261207);

        for (int trial = 0; trial < 120; trial++)
        {
            int targetAmount = rng.Next(0, 36); // [0, 35]
            int rawCoinCount = rng.Next(1, 8);  // 1..7 raw coins (intentionally includes duplicates & unsorted order)
            int[] rawCoins = new int[rawCoinCount];

            for (int i = 0; i < rawCoinCount; i++)
            {
                rawCoins[i] = rng.Next(1, 26); // coin values 1..25
            }

            // Alternate between Solve() and ParseAndSolve() so both entry points are cross-checked.
            bool viaParseAndSolve = trial % 2 == 1;
            AssertMatchesBfsOracleAndAllInvariants(targetAmount, rawCoins, viaParseAndSolve);
        }
    }

    [Fact]
    public void BruteForceBacktrackingCrossCheck_SmallAmounts0To14_MatchesBothBfsOracleAndProductionDp()
    {
        int[][] smallCoinSets =
        [
            [1, 3, 4],
            [2, 5, 7],
            [3, 4, 6],
            [4, 5, 9],
            [2, 4, 8]
        ];

        foreach (int[] coins in smallCoinSets)
        {
            for (int amount = 0; amount <= 14; amount++)
            {
                int? bruteForceMin = ComputeBruteForceMinimum(amount, coins, 0);
                int?[] bfsDist = ComputeBfsShortestPaths(amount, coins);
                CoinChangeResult dpResult = _service.Solve(new CoinChangeInput(amount, coins));

                Assert.True(dpResult.IsValid);
                Assert.Equal(bruteForceMin, bfsDist[amount]);
                Assert.Equal(bruteForceMin, dpResult.MinimumCoins);
                Assert.Equal(bruteForceMin.HasValue, dpResult.IsSolvable);
                CoinChangeTraceVerifier.VerifyAllValidResultInvariants(dpResult);
            }
        }
    }
}
