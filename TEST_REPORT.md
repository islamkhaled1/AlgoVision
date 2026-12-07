# AlgoVision — Automated QA & Test Execution Report

## 1. Executive Summary

An automated xUnit test suite (`Tests\AlgoVision.Tests\AlgoVision.Tests.csproj`) was created, added to `AlgoVision.sln`, and executed against the AlgoVision Coin Change Dynamic Programming application on **.NET 10.0**.

| Metric | Final Regression Run (Post-Fix) | Initial Run (Pre-Fix) |
|---|---|---|
| **Test Framework** | xUnit `2.9.3`, `xunit.runner.visualstudio` `3.1.4`, `Microsoft.NET.Test.Sdk` `17.14.1`, `Microsoft.AspNetCore.Mvc.Testing` `10.0.15` | Same |
| **SDK / Runtime** | .NET SDK `10.0.404` / .NET Runtime `10.0.15` (64-bit, Windows) | Same |
| **Build Warnings / Errors** | `0` warnings / `0` errors | `0` warnings / `0` errors |
| **Total Test Cases Executed** | **100** | 97 |
| **Passed** | **100** | 96 |
| **Failed** | **0** | 1 *(caught `DEF-001`)* |
| **Skipped** | **0** | 0 |
| **Test Execution Time** | `2.0568 Seconds` (total elapsed: `9.29s`) | `2.1392 Seconds` (total elapsed: `9.59s`) |

### Verdict: **ALL PASS (100 / 100)**
- **Algorithmic Core (`CoinChangeService`)**: **100% PASS** (`65/65` unit tests including raw input length/token guards + `12/12` oracle cross-check suites covering **824** independent `(amount, coinSet)` evaluations). Zero algorithmic, reconstruction, validation, or bidirectional trace-replay defects detected.
- **ASP.NET Core MVC HTTP Pipeline (`CoinChangeIntegrationTests`)**: **100% PASS** (`23/23`). Production defect `DEF-001` (antiforgery header downgrading `X-Frame-Options` on `GET /`) has been fixed in `AlgoVision\Program.cs` and independently verified as **RESOLVED**.

---

## 2. Exact Command Executed & Real Final Output

### Command
```powershell
dotnet test d:\repos\AlgoVision\AlgoVision.sln --verbosity normal
```

### Actual Console Output Excerpt (Verbatim — Final Regression Run)
```text
Test run for d:\repos\AlgoVision\Tests\AlgoVision.Tests\bin\Debug\net10.0\AlgoVision.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
[xUnit.net 00:00:00.00] xUnit.net VSTest Adapter v3.1.4+50e68bbb8b (64-bit .NET 10.0.15)
[xUnit.net 00:00:00.14]   Discovering: AlgoVision.Tests
[xUnit.net 00:00:00.25]   Discovered:  AlgoVision.Tests
[xUnit.net 00:00:00.33]   Starting:    AlgoVision.Tests
...
  Passed AlgoVision.Tests.CoinChangeServiceTests.Case20l_RawDenominationsInputLengthGuard_1000CharsAcceptedAnd1001CharsRejected [< 1 ms]
  Passed AlgoVision.Tests.CoinChangeServiceTests.Case20k_RawTargetInputLengthGuard_64CharsAcceptedAnd65CharsRejected [< 1 ms]
  Passed AlgoVision.Tests.CoinChangeServiceTests.Case20m_RawDenominationTokensGuard_200TokensAcceptedAnd201TokensRejected [1 ms]
  Passed AlgoVision.Tests.CoinChangeServiceTests.Case14_LargeSupportedAmount500_ExecutesFastWithExactOptimalSolutionAndValidTrace [35 ms]
...
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_Impossible7With24_Returns200WithNoSolution [11 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_NonGreedy6With134_Returns200WithMin2AndSelected33 [7 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_ZeroTarget0With125_Returns200WithZeroTargetStatus [5 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.GetHomePage_Returns200HtmlWithAntiforgeryTokenAndSecurityHeaders [16 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_MalformedJsonBody_Returns400BadRequestWithoutUnhandled500 [11 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_ValidClassic11With125_Returns200ExactCamelCaseContractAndValidTrace [7 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_WhenUnhandledExceptionOccurs_ReturnsSafeJson500WithoutStackTrace [161 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.GetErrorPage_Returns200HtmlWithoutExposingStackTraces [14 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_EmptyJsonObjectBody_Returns400BadRequestWithValidationErrors [5 ms]
[xUnit.net 00:00:01.35]   Finished:    AlgoVision.Tests
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_WithCookieAndInvalidTokenHeader_Returns400BadRequest [4 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_WithTokenHeaderButMissingCookie_Returns400BadRequest [4 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_WithoutAntiforgeryCookieOrHeader_Returns400BadRequest [2 ms]
  Passed AlgoVision.Tests.CoinChangeIntegrationTests.PostExecute_WithCookieButMissingHeader_Returns400BadRequest [3 ms]

Test Run Successful.
Total tests: 100
     Passed: 100
 Total time: 2.0568 Seconds

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:09.29
```

---

## 3. Suite-by-Suite Breakdown

| Test Class | File | Total | Passed | Failed | Skipped |
|---|---|---:|---:|---:|---:|
| `CoinChangeServiceTests` | `Tests\AlgoVision.Tests\CoinChangeServiceTests.cs` | 65 | 65 | 0 | 0 |
| `CoinChangeOracleCrossCheckTests` | `Tests\AlgoVision.Tests\CoinChangeOracleCrossCheckTests.cs` | 12 | 12 | 0 | 0 |
| `CoinChangeIntegrationTests` | `Tests\AlgoVision.Tests\CoinChangeIntegrationTests.cs` | 23 | 23 | 0 | 0 |
| **Total** | | **100** | **100** | **0** | **0** |

Supporting helper: `Tests\AlgoVision.Tests\TestHelpers\CoinChangeTraceVerifier.cs` (shared DP table, reconstruction, and lossless forward/backward trace-replay invariant verifier).

---

## 4. Test Suite Inventory

### 4.1 Unit Tests (`CoinChangeServiceTests.cs` — 65/65 Passed)

| Req # | Scenario | Test Method(s) | Cases | Result |
|---:|---|---|---:|---|
| 1 | Classic `11 / [1, 2, 5]` -> min 3, `[5, 5, 1]`, 28 steps | `Case01_ClassicAmount11WithCoins125_ReturnsMin3AndSelected551` | 1 | Passed |
| 2 | Non-greedy `6 / [1, 3, 4]` -> min 2, `[3, 3]` + `63 / [1, 5, 10, 21, 25]` -> min 3, `[21, 21, 21]` | `Case02_NonGreedyAmount6WithCoins134_FindsOptimalTwoCoins3And3`, `Case02b_NonCanonicalAmount63WithCoins1_5_10_21_25_BeatsGreedyWithThree21s` | 2 | Passed |
| 3 | Impossible `7 / [2, 4]` -> `NoSolution`, `IsSolvable=false`, `MinimumCoins=null` | `Case03_ImpossibleAmount7WithEvenCoins2And4_ReturnsNoSolution` | 1 | Passed |
| 4 | Zero target `0 / [1, 2, 5]` -> min 0, `DpTable=[0]`, `ZeroTarget` | `Case04_ZeroTargetAmountWithCoins125_ReturnsZeroTargetBaseCase` | 1 | Passed |
| 5 | Single denomination (solvable `12/[3]`, exact match `5/[5]`, impossible `10/[3]`) | `Case05a_...`, `Case05b_...`, `Case05c_...` | 3 | Passed |
| 6 | Duplicate denominations (`"5, 1, 5, 2, 1"` -> `[1, 2, 5]`, `RemovedDuplicateCount=2`, plus raw count > 20 with <= 20 unique) | `Case06a_...`, `Case06b_...` | 2 | Passed |
| 7 | Unsorted denominations (`"5, 1, 2"`, `"5, 2, 1"`, `[2, 5, 1]`) -> sorted ascending, deterministic trace | `Case07_UnsortedDenominations_NormalizedAscendingWithIdenticalDeterministicTrace` | 1 | Passed |
| 8 | Multiple optimal combinations (`10/[2,3,5]`, `8/[1,3,4,5]`, `12/[1,4,6,8]`) -> optimal, tie-keeping, deterministic | `Case08_MultipleOptimalCombinations_ProducesValidOptimalAndDeterministicResult` (Theory) | 3 | Passed |
| 9 | Empty denominations (positive target invalid with exact message; zero target valid 0 coins; both `ParseAndSolve` & `Solve`) | `Case09a_...` (3), `Case09b_...` (1), `Case09c_...` (3) | 7 | Passed |
| 10 | Zero denomination (`"0, 1, 2"`, `[0, 1, 2]`, target 0 with `"0, 1, 2"`) | `Case10_ZeroDenomination_RejectedForBothParseAndSolveAndZeroTarget` | 1 | Passed |
| 11 | Negative denomination (`"-2, 5"`, `[-2, 5]`) | `Case11_NegativeDenomination_RejectedForBothParseAndSolve` | 1 | Passed |
| 12 | Negative target amount (`"-5"`, `-5`) | `Case12_NegativeTargetAmount_RejectedForBothParseAndSolve` | 1 | Passed |
| 13 | Amount below all denominations (`3 / [5, 10]`) -> impossible, 0 steps, `dp=[0, null, null, null]` | `Case13_AmountBelowAllDenominations_ReturnsImpossibleWithZeroStepsAndNullEntries` | 1 | Passed |
| 14 | Large supported amount (`500 / [1, 5, 10, 21, 25]`) -> min 20 (`20 x 25`), executed in `35 ms` | `Case14_LargeSupportedAmount500_ExecutesFastWithExactOptimalSolutionAndValidTrace` | 1 | Passed |
| 15 | Reconstruction invariants (`SelectedCoins`, `SelectedCoinCounts`, `ReconstructionPath`) | `Case15_ReconstructionPathAndSelectedCoins_SatisfyAllMathematicalInvariants` (Theory) | 5 | Passed |
| 16 | Hand-verified full DP tables (`15/[3,5,7]`, `14/[2,5,9]`) | `Case16_DpTableCorrectness_MatchesHandVerifiedExactTables` | 1 | Passed |
| 17 | Execution trace correctness covering all 4 `DecisionReason` categories (`Improved`, `NotBetter`, `TieKeptExisting`, `PredecessorUnreachable`) | `Case17_ExecutionTrace_CoversAllFourDecisionReasonsWithExactStepArithmetic` | 1 | Passed |
| 18 | Initial visualization state (`dp[0]=0`, `dp[1..A]=null`, `stepIndex=1`) | `Case18_InitialVisualizationState_StartsAtBaseCaseAndStepIndexOne` | 1 | Passed |
| 19 | Lossless forward & backward trace replay across diverse solvable/unsolvable/zero/below-min cases | `Case19_ForwardAndBackwardReplay_MatchesBackendTablesAndRestoresInitialState100Percent` (Theory) | 6 | Passed |
| 20 | Input limits (`500/501`, `20/21`, `1000000/1000001`), custom `CoinChangeOptions`, invalid string formats (`abc`, `1,,5`, overflow ints, decimals, etc.), null input, multi-error aggregation, null options fallback, whitespace trimming, `int.MinValue`/`int.MaxValue`, **raw input guards**: target length `64/65` (`Case20k`), denominations string length `1000/1001` (`Case20l`), raw token count `200/201` (`Case20m`) | `Case20a_...` through `Case20m_...` | 25 | Passed |

### 4.2 Independent Oracle Cross-Check Tests (`CoinChangeOracleCrossCheckTests.cs` — 12/12 Passed)

An independent **unweighted Breadth-First Search (BFS)** shortest-path oracle (level-by-level queue traversal from amount `0`) and an independent **exhaustive brute-force backtracking** oracle (for small amounts `0..14`) were executed against `CoinChangeService`:

| Test Method | Coverage | Individual `(amount, coinSet)` Checks | Result |
|---|---|---:|---|
| `ExhaustiveCrossCheck_DiverseCoinSetsForAllAmounts0To40_MatchesBfsOracleAndAllInvariants` (9 coin sets: `[1,3,4]`, `[2,5,7]`, `[3,6,9]`, `[1,5,10,21,25]`, `[4,7,11]`, `[2,3,7,13]`, `[1,2,5]`, `[5,10,25]`, `[6,9,20]`) | All amounts `0..40` | 369 | Passed |
| `ExhaustiveCrossCheck_SingleDenominationSets1To10ForAmounts0To25_MatchesBfsOracle` | Coins `[1]`..`[10]`, amounts `0..25` | 260 | Passed |
| `DeterministicRandomBattery_120RandomCasesAmounts0To35_MatchesBfsOracleAndAllInvariants` | Fixed seed `20261207`, `amount ∈ [0, 35]`, 1–7 unsorted/duplicate coins, alternating `Solve` & `ParseAndSolve` | 120 | Passed |
| `BruteForceBacktrackingCrossCheck_SmallAmounts0To14_MatchesBothBfsOracleAndProductionDp` | 5 coin sets × amounts `0..14` | 75 | Passed |
| **Total Independent Oracle Verifications** | | **824** | **100% Match** |

### 4.3 ASP.NET Core MVC Integration Tests (`CoinChangeIntegrationTests.cs` — 23/23 Passed)

| Test Method | HTTP Scenario | Result |
|---|---|---|
| `GetHomePage_Returns200HtmlWithAntiforgeryTokenAndSecurityHeaders` | `GET /` -> 200 HTML, `__RequestVerificationToken`, security headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`) | **Passed** *(verified after `DEF-001` fix)* |
| `GetHealth_Returns200JsonWithHealthyStatusAndAlgoVisionService` | `GET /CoinChange/Health` -> 200 JSON `{ status: "healthy", service: "AlgoVision" }` | Passed |
| `PostExecute_WithoutAntiforgeryCookieOrHeader_Returns400BadRequest` | `POST /CoinChange/Execute` without CSRF cookie or header -> 400 | Passed |
| `PostExecute_WithCookieButMissingHeader_Returns400BadRequest` | `POST /CoinChange/Execute` with cookie only -> 400 | Passed |
| `PostExecute_WithCookieAndInvalidTokenHeader_Returns400BadRequest` | `POST /CoinChange/Execute` with tampered token -> 400 | Passed |
| `PostExecute_WithTokenHeaderButMissingCookie_Returns400BadRequest` | `POST /CoinChange/Execute` with header only -> 400 | Passed |
| `PostExecute_ValidClassic11With125_Returns200ExactCamelCaseContractAndValidTrace` | `POST /CoinChange/Execute` `11 / "1, 2, 5"` -> 200 camelCase JSON, min 3, `[5,5,1]`, `dpTable[12]`, `steps[28]` + replay | Passed |
| `PostExecute_NonGreedy6With134_Returns200WithMin2AndSelected33` | `POST /CoinChange/Execute` `6 / "1, 3, 4"` -> 200 JSON, min 2, `[3, 3]` | Passed |
| `PostExecute_Impossible7With24_Returns200WithNoSolution` | `POST /CoinChange/Execute` `7 / "2, 4"` -> 200 JSON, `isSolvable: false`, `status: "NoSolution"` | Passed |
| `PostExecute_ZeroTarget0With125_Returns200WithZeroTargetStatus` | `POST /CoinChange/Execute` `0 / "1, 2, 5"` -> 200 JSON, `status: "ZeroTarget"`, `minimumCoins: 0` | Passed |
| `PostExecute_InvalidInputs_Returns400BadRequestWithValidationErrors` (9 Theory cases) | `"-1"`, `"501"`, `"abc"`, `""`, `"0, 2"`, `"-2, 5"`, `""` denoms, `"1,,5"`, `"abc"` denoms -> 400 JSON with `isValid: false` & `validationErrors` | Passed (9/9) |
| `PostExecute_EmptyJsonObjectBody_Returns400BadRequestWithValidationErrors` | `POST /CoinChange/Execute` `{}` -> 400 JSON | Passed |
| `PostExecute_MalformedJsonBody_Returns400BadRequestWithoutUnhandled500` | `POST /CoinChange/Execute` `{not-valid-json` -> 400 JSON | Passed |
| `GetErrorPage_Returns200HtmlWithoutExposingStackTraces` | `GET /CoinChange/Error` -> 200 HTML without stack traces | Passed |
| `PostExecute_WhenUnhandledExceptionOccurs_ReturnsSafeJson500WithoutStackTrace` | Simulated unhandled service exception -> 500 JSON `{ status: "ServerError", message, requestId }`, no secret/stack-trace leakage, security headers preserved | Passed |

---

## 5. Invariant Verification Summary

Every valid solver result in unit tests, all 824 oracle cross-checks, and the HTTP JSON integration responses passed all invariants enforced by `CoinChangeTraceVerifier`:

1. **DP & BFS Optimality**: `result.DpTable[x] == bfsShortestPath[x]` for every subproblem `0 <= x <= targetAmount`; `result.IsSolvable == bfsShortestPath[targetAmount].HasValue`; `result.MinimumCoins == bfsShortestPath[targetAmount]`.
2. **Unreachable Symmetry**: `dpTable[0] == 0`, `coinUsedTable[0] == null`; for all `1 <= x <= A`, `dpTable[x].HasValue == coinUsedTable[x].HasValue` (unreachable states strictly remain `null`).
3. **Reconstruction Soundness**:
   - `SelectedCoins.Sum() == TargetAmount` and `SelectedCoins.Count == MinimumCoins`.
   - Every selected coin belongs to `NormalizedDenominations` and `SelectedCoins` is sorted descending.
   - `SelectedCoinCounts` matches the descending frequency grouping of `SelectedCoins`.
   - `ReconstructionPath` starts at `TargetAmount`, terminates at `0`, has continuous hops (`hop[i].ToAmount == hop[i+1].FromAmount`), matches `CoinUsedTable[hop.FromAmount]`, decrements `DpTable` by exactly `1` per hop, and matches `SelectedCoins` as a multiset.
4. **Trace Arithmetic & Coverage**:
   - Contiguous 1-based `StepIndex` (`1..TotalSteps`), monotonic non-decreasing subproblem amount, strictly ascending coin order per subproblem.
   - Exact total step count equals $\sum_{c \in C,\, c \le A} (A - c + 1)$.
   - Exact predecessor (`x - c`), candidate (`dp[x - c] + 1`), `WasUpdated`, and `DecisionReason` (`Improved`, `NotBetter`, `TieKeptExisting`, `PredecessorUnreachable`).
5. **Lossless Forward & Backward Visualization Replay**:
   - **Forward**: Starting from initial state `dp = [0, null, ..., null]`, `coinUsed = [null, ..., null]`, applying every `AlgorithmStep` sequentially yields 100% element-by-element equality with backend `DpTable` and `CoinUsedTable`.
   - **Backward**: Starting from final backend `DpTable` and `CoinUsedTable`, reverting every `AlgorithmStep` in reverse order (`TotalSteps -> 1`) restores initial state `dp = [0, null, ..., null]` and `coinUsed = [null, ..., null]` 100%.

---

## 6. Defect Tracking

### `DEF-001` — `GET /` Downgraded `X-Frame-Options` from `DENY` to `SAMEORIGIN` — **RESOLVED**

- **Severity**: Medium (Security Header Policy Inconsistency)
- **Status**: **RESOLVED & VERIFIED**
- **Originally Failing Test**: `AlgoVision.Tests.CoinChangeIntegrationTests.GetHomePage_Returns200HtmlWithAntiforgeryTokenAndSecurityHeaders`
- **Root Cause**: Rendering `@Html.AntiForgeryToken()` on `Views\CoinChange\Index.cshtml` caused ASP.NET Core's `DefaultAntiforgery` to emit `X-Frame-Options: SAMEORIGIN` before `Program.cs`'s `OnStarting` callback executed `headers.TryAdd("X-Frame-Options", "DENY")`.
- **Resolution Applied in `AlgoVision\Program.cs`**:
  - Added `options.SuppressXFrameOptionsHeader = true;` in `AddAntiforgery(...)` (line 34).
  - Updated security headers middleware to assign `headers["X-Content-Type-Options"] = "nosniff"`, `headers["X-Frame-Options"] = "DENY"`, and `headers["Referrer-Policy"] = "strict-origin-when-cross-origin"` directly (lines 45–47).
- **Regression Verification**: Re-executed `dotnet test d:\repos\AlgoVision\AlgoVision.sln --verbosity normal` -> `GetHomePage_Returns200HtmlWithAntiforgeryTokenAndSecurityHeaders` **PASSED** (`16 ms`); full suite achieved **100 / 100 Passed (0 Failed, 0 Skipped)**.
