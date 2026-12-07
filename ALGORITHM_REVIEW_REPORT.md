# AlgoVision — Independent Mathematical & Backend Algorithm Review Report

**Reviewer:** Agent 3 — Algorithm Specialist & Independent Backend Reviewer  
**Target Codebase:** `d:\repos\AlgoVision\AlgoVision\` (`.NET 10.0` / ASP.NET Core MVC)  
**Scope:** Full line-by-line audit of `Services/CoinChangeService.cs`, `Services/Interfaces/ICoinChangeService.cs`, `Models/*.cs`, `Options/CoinChangeOptions.cs`, `ViewModels/*.cs`, `Controllers/CoinChangeController.cs`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, and `Views/Shared/Error.cshtml`.  
**Independent Verification:** Manual mathematical proofs, hand-traced canonical & non-canonical inputs, plus an independent out-of-tree .NET 10 verification harness (`771,600` assertions passing, `0` failures) comparing `CoinChangeService` against a separate reference DP oracle across canonical cases, edge cases, and `200` randomized fuzz instances with lossless forward & backward trace replay checks and worst-case JSON payload benchmarking.

---

## Executive Verdict

> **VERDICT: APPROVED** (0 Critical, 0 Major, 5 Minor, 6 Observations)

The core Coin Change dynamic programming implementation in `CoinChangeService.cs` is **mathematically sound, optimal, deterministic, overflow-safe, and trace-lossless**. All 8 audit pillars pass core correctness and security requirements. Five **Minor** weaknesses (documentation of trace space overhead, lack of raw input length / raw duplicate token cap before splitting, Int32-overflow validation message classification, duplicated validation code between `Solve` and `ParseAndSolve`, and unchecked `ModelState` on malformed JSON) and six **Observations** are documented below with exact file/line citations and concrete fixes for hardening.

### Issue Summary Matrix

| ID | Severity | Area | Location | Summary |
|---|---|---|---|---|
| **M-1** | **Minor** | Complexity & Payload Docs | `Models/CoinChangeResult.cs:15-16`, `Services/CoinChangeService.cs:384-385, 414-415, 448-449` | `SpaceComplexity` reports `"O(A)"` without documenting the `O(n × A)` trace memory/serialization overhead (~3.56 MB JSON at worst case `A=500, n=20`). |
| **M-2** | **Minor** | Input Guardrails / DoS Resilience | `Services/CoinChangeService.cs:90-156, 210-254`, `Controllers/CoinChangeController.cs:101` | `MaxDenominations` is enforced only *after* `Split(',')` and `.Distinct()`; unbounded duplicate tokens (e.g., 50,000 `"1"`s) are accepted and allocated without a raw token/length cap. |
| **M-3** | **Minor** | Overflow String Parsing & UX | `Services/CoinChangeService.cs:65-69, 99-104` | Int32-overflow strings (e.g., `"99999999999999999999"`) safely reject without crashing, but emit generic format errors rather than max-exceeded/negative errors; `NumberStyles.Integer` also accepts `"-0"` as target `0` and leading `+` signs. |
| **M-4** | **Minor** | Maintainability & Validation Messaging | `Services/CoinChangeService.cs:41, 75, 106-157, 210-256` | Denomination validation/normalization logic is duplicated between `ParseAndSolve` and `ValidateAndNormalizeDenominations` (drift risk); empty denominations with negative/invalid target emit `"for a positive target"` wording. |
| **M-5** | **Minor** | API Binding Error Handling | `Controllers/CoinChangeController.cs:101-112`, `ViewModels/CoinChangeExecuteRequest.cs:6-11` | `Execute` ignores `ModelState.IsValid`; malformed JSON or numeric `targetAmountInput` (e.g., `11` instead of `"11"`) binds `request = null`, producing missing-field messages on both fields instead of a malformed-JSON error. |
| **O-1** | **Observation** | Config Boundary Safety | `Program.cs:20`, `Services/CoinChangeService.cs:266` | `MaxAmount` options validation has no upper sanity bound (`o.MaxAmount >= 0`); misconfiguring `MaxAmount = int.MaxValue` would overflow `targetAmount + 1` in `new int?[targetAmount + 1]`. |
| **O-2** | **Observation** | Trace Allocation Efficiency | `Services/CoinChangeService.cs:270` | `new List<AlgorithmStep>()` grows via ~14 array resizes up to 16,384 slots at worst case; exact initial capacity $\sum_{c \le A}(A - c + 1)$ avoids reallocations. |
| **O-3** | **Observation** | Reconstruction Post-Condition | `Services/CoinChangeService.cs:468-493` | `ReconstructOptimalCoins` guards upper hop count (`hopGuard >= expectedCoins`), but omits a defensive post-loop check `selectedCoins.Count != expectedCoins`. |
| **O-4** | **Observation** | Culture Consistency in Trace Text | `Services/CoinChangeService.cs:306, 325-341` | `beforeText` formats with `CultureInfo.InvariantCulture`, while surrounding interpolated numbers use `CurrentCulture`. |
| **O-5** | **Observation** | Empty Trace When `A < min(coins)` | `Services/CoinChangeService.cs:279-282, 392-420` | Early `break` on `coin > amount` yields `TotalSteps = 0` for solvable-checked impossible cases like `(3, [5, 10])`; mathematically exact, but frontend playback must handle `steps.length === 0` gracefully. |
| **O-6** | **Observation** | JSON Exception Branch Coverage | `Program.cs:94-96` | `IsJsonApiPath` covers `/CoinChange/Execute` and `/api`, excluding `/CoinChange/Health` (low risk since `Health()` returns a static object). |

---

## Detailed Audit by Checklist Pillar

### 1. Mathematical Recurrence & Initialization — **PASS**

- **Base Case & Initialization (`Services/CoinChangeService.cs:266-268`):**
  - `dp` and `coinUsed` are allocated as `new int?[targetAmount + 1]` (indices `0..targetAmount`, all initialized to `null`), with `dp[0] = 0` explicitly set.
  - `dp[1..targetAmount] = null` cleanly represents $+\infty$ (unreachable), and `coinUsed[0..targetAmount] = null`.
- **Loop Bounds & Off-by-One Verification (`Services/CoinChangeService.cs:274-286`):**
  - Outer loop runs `for (int amount = 1; amount <= targetAmount; amount++)`. For `targetAmount == 0`, the loop executes `0` times and line 363 handles the `ZeroTarget` base case cleanly.
  - Inner loop iterates `normalizedCoins` (strictly positive, deduplicated, sorted ascending via `.Distinct().OrderBy(c => c)` at lines `144-147` and `241-244`).
  - Line `279-282`: `if (coin > amount) { break; }` is valid because `normalizedCoins` is sorted ascending; every subsequent coin also satisfies `coin > amount`.
  - Consequently, after line `282`, $1 \le \text{coin} \le \text{amount} \le \text{targetAmount}$, guaranteeing $0 \le \text{predecessorAmount} = \text{amount} - \text{coin} < \text{amount}$. All array accesses `dp[predecessorAmount]`, `dp[amount]`, and `coinUsed[amount]` are strictly in-bounds, and `dp[predecessorAmount]` is already finalized before being read.
- **Recurrence Correctness (`Services/CoinChangeService.cs:290-324`):**
  - Reachability check (`!predecessorValue.HasValue`, line `290`) ensures only reachable predecessor states generate candidate transitions.
  - Candidate computation `int candidate = checked(predecessorValue.Value + 1)` (line `312`) and update condition `if (!bestBefore.HasValue || candidate < bestBefore.Value)` (line `317`) implement:
    $$dp[x] = \min\left(\{dp[x]\} \cup \{dp[x - c] + 1 \mid c \in C,\, c \le x,\, dp[x - c] \neq \infty\}\right)$$
  - By strong induction on $x \in [0, A]$, $dp[x]$ computes the exact minimum coin count (or `null` iff no combination sums to $x$).

---

### 2. Optimality & Deterministic Tie-Breaking — **PASS**

- **Determinism Proof:**
  - Before DP executes, denominations are deduplicated and sorted ascending (`Services/CoinChangeService.cs:144-147`, `241-244`).
  - Line `317` uses strict `<` (`candidate < bestBefore.Value`). When two coins achieve the same minimum count for subproblem `amount`, the **smallest coin** sets `dp[amount]` and `coinUsed[amount]` first, and larger tying coins take the `ReasonTieKeptExisting` branch (line `331-336`) without mutating state.
  - Because `dp[x]` depends solely on optimal counts (optimal substructure), keeping the first (smallest) tying coin preserves global optimality while guaranteeing identical `DpTable`, `CoinUsedTable`, `Steps`, `ReconstructionPath`, and `SelectedCoins` regardless of input permutation or duplicates.
- **Hand-Traced & Empirically Verified Canonical / Non-Canonical Inputs:**

| Input `(Amount, Coins)` | Expected Optimal | Service `MinimumCoins` | Service `SelectedCoins` | `ReconstructionPath` | `Status` | `Steps` / `Updates` | Verdict |
|---|---|---|---|---|---|---|---|
| `(11, [1, 2, 5])` | `3` (`5+5+1`) | `3` | `[5, 5, 1]` | `11→10 (1), 10→5 (5), 5→0 (5)` | `OptimalSolutionFound` | `28` / `17` | **PASS** |
| `(6, [1, 3, 4])` (Greedy Trap) | `2` (`3+3`) | `2` | `[3, 3]` | `6→3 (3), 3→0 (3)` | `OptimalSolutionFound` | `13` / `9` | **PASS** |
| `(7, [2, 4])` | Impossible (`null`) | `null` | `[]` | `[]` | `NoSolution` | `10` / `4` | **PASS** |
| `(0, [1, 2, 5])` | `0` (`[]`) | `0` | `[]` | `[]` | `ZeroTarget` | `0` / `0` | **PASS** |
| `(63, [1, 5, 10, 21, 25])` | `3` (`21+21+21`) | `3` | `[21, 21, 21]` | `63→42 (21), 42→21 (21), 21→0 (21)` | `OptimalSolutionFound` | `258` / `91` | **PASS** |
| `(3, [5, 10])` (`A < min(coins)`) | Impossible (`null`) | `null` | `[]` | `[]` | `NoSolution` | `0` / `0` | **PASS** |
| `(11, [5, 1, 2, 5, 2, 1])` | `3` (`5+5+1`), `3` dups removed | `3` | `[5, 5, 1]` | Identical to `[1, 2, 5]` | `OptimalSolutionFound` | `28` / `17` | **PASS** |
| `(500, [1..20])` (Max Boundary) | `25` (`25 × 20`) | `25` | `25 × 20` | `500→480→…→0` | `OptimalSolutionFound` | `9,810` / `975` | **PASS** |

- **Randomized Oracle Stress Test:** `200` randomized instances (`A ∈ [0, 119]`, `1–11` random coins in `[1, 49]` including duplicates/unsorted inputs) matched an independent reference DP oracle `100%` (zero discrepancies).

---

### 3. Solution Reconstruction — **PASS**

Inspected `ReconstructOptimalCoins` (`Services/CoinChangeService.cs:456-494`):
- **Predecessor Invariant:** Whenever `dp[x]` is updated to `dp[x - c] + 1` (line `319`), `coinUsed[x]` is atomically set to `c` (line `320`) where $c \in C$, $1 \le c \le x$, and `dp[x - c]` is non-null and finalized. Hence for every reachable $x > 0$, $x' = x - \text{coinUsed}[x] < x$ with $dp[x'] = dp[x] - 1$.
- **Termination & Safety Guard:** Loop `while (remaining > 0)` (line `468`) checks `!usedCoin.HasValue || usedCoin.Value <= 0 || usedCoin.Value > remaining || hopGuard >= expectedCoins` (line `471`), throwing `InvalidOperationException` if invariants were ever violated, guaranteeing termination and preventing infinite loops.
- **Exactness:** Telescoping sum of coins across hops equals `targetAmount - 0 = targetAmount`; coin count equals `dp[targetAmount]`; all selected coins belong to `NormalizedDenominations`; `SelectedCoins` is sorted descending (line `485`); `SelectedCoinCounts` groups and sorts descending by denomination (lines `487-491`).
- **Base & Impossible Cases:** For `targetAmount == 0` (lines `363-390`) and `!minimumCoins.HasValue` (lines `393-420`), `ReconstructOptimalCoins` is bypassed and `SelectedCoins`, `SelectedCoinCounts`, and `ReconstructionPath` are all empty arrays.
- *Observation (O-3):* Adding `if (selectedCoins.Count != expectedCoins)` after the `while` loop would complete defensive symmetry against under-counting corruption.

---

### 4. Integer Overflow & Sentinel Safety — **PASS (with Minor UX Finding M-3 & Observation O-1)**

- **No Magic Sentinels / No `int.MaxValue + 1` Overflow:**
  - Unreachable states use `int?` (`null`) throughout `dp`, `coinUsed`, `MinimumCoins`, and `AlgorithmStep` (`PredecessorValue`, `CandidateValue`, `BestValueBefore`, `BestValueAfter`). No sentinel integer can leak into JSON responses or arithmetic.
  - Line `312` wraps candidate addition in `checked(predecessorValue.Value + 1)` and is reachable only when `predecessorValue.HasValue` is true. Because every coin is $\ge 1$, $dp[x] \le x \le \text{targetAmount} \le \text{MaxAmount} = 500$, far below `int.MaxValue`.
- **`int.TryParse` Overflow Handling (`Services/CoinChangeService.cs:66, 100`):**
  - Extreme strings (`"99999999999999999999"`, `"-99999999999999999999"`) cause `int.TryParse` to return `false` safely without throwing `OverflowException`. However, they map to generic format errors instead of range errors (see **M-3**).
- **Boundary Enforcement:**
  - `MaxAmount = 500` (`ValidateTargetAmountRange`, line `176`): `500` accepted, `501` rejected.
  - `MaxDenominationValue = 1_000_000` (lines `112`, `216`): `1_000_000` accepted, `1_000_001` rejected. Note that a valid coin `1_000_000` with `targetAmount = 11` safely triggers `if (coin > amount) break;` (line `279`) with zero indexing or overflow risk.
  - `MaxAmount` options validation (`Program.cs:20`) checks `o.MaxAmount >= 0` with no upper cap; see **O-1**.

---

### 5. Input Validation & Edge Cases (`Solve` vs `ParseAndSolve`) — **PASS (with Minor Findings M-2, M-3, M-4)**

Both `Solve(CoinChangeInput)` and `ParseAndSolve(string?, string?)` were audited side-by-side and empirically tested:

| Edge Case | `Solve(...)` Behavior | `ParseAndSolve(...)` Behavior | Parity? |
|---|---|---|---|
| `null` input | Invalid (`input`: cannot be null) | N/A (`null, null` -> Invalid on both fields) | Yes |
| Negative target (`-1`) | Invalid (`Target amount cannot be negative.`) | Invalid (`Target amount cannot be negative.`) | Yes |
| Target `> MaxAmount` (`501`) | Invalid (`maximum supported target amount (500)`) | Invalid (`maximum supported target amount (500)`) | Yes |
| `target = 0`, empty denominations | Valid (`Status = ZeroTarget`, `min = 0`) | Valid for `""`, `"   "`, `null` (`ZeroTarget`) | Yes |
| `target = 0`, invalid coins (`[-1]`, `","`, `1..21`) | Invalid (rejects invalid coins even when `A = 0`) | Invalid (rejects invalid coins even when `A = 0`) | Yes |
| `target > 0`, empty denominations | Invalid (`enter at least one denomination...`) | Invalid (`enter at least one denomination...`) | Yes |
| `target = -5`, empty denominations | Invalid (2 errors; mentions "positive target" — see **M-4**) | Invalid (2 errors; mentions "positive target" — see **M-4**) | Yes |
| Zero or negative coin (`0`, `-3`) | Invalid (`must be positive integers`) | Invalid (`must be positive integers`) | Yes |
| Coin `> MaxDenominationValue` | Invalid (`cannot exceed 1000000`) | Invalid (`cannot exceed 1000000`) | Yes |
| Duplicates & unsorted coins | Deduplicated, sorted ascending, `RemovedDuplicateCount` accurate | Identical | Yes |
| `20` unique + duplicates (`30` raw) | Valid (`RemovedDuplicateCount = 10`) | Valid (`RemovedDuplicateCount = 10`) | Yes |
| `21` unique coins | Invalid (`maximum of 20 unique coin denominations`) | Invalid (`maximum of 20 unique coin denominations`) | Yes |
| Empty comma segments (`"1,,5"`, `",1"`, `"1,"`) | N/A | Invalid (`Split(',')` retains empty tokens -> `hasFormatError`) | N/A |
| `"-0"` target / `"+11"` target | N/A | Accepted as `0` / `11` via `NumberStyles.Integer` (see **M-3**) | N/A |
| `50,000` duplicate `"1"`s | Accepted (`RemovedDuplicateCount = 49999`) — see **M-2** | Accepted (`RemovedDuplicateCount = 49999`) — see **M-2** | Yes |

No behavioral inconsistency exists between `Solve` and `ParseAndSolve` today; however, validation code is duplicated across lines `106-157` and `210-256` (**M-4**).

---

### 6. Execution Trace Fidelity — **PASS**

Inspected `CoinChangeService.cs:270-361` and `Models/AlgorithmStep.cs:7-78`:
- **All 4 Decision Branches Verified:**
  1. `PredecessorUnreachable` (lines `290-309`): `PredecessorValue = null`, `CandidateValue = null`, `BestValueAfter == BestValueBefore`, `CoinUsedAfter == CoinUsedBefore`, `WasUpdated = false`.
  2. `Improved` (lines `317-330`, `344-359`): `CandidateValue = PredecessorValue + 1`, `BestValueAfter = CandidateValue`, `CoinUsedAfter = CoinBeingTried`, `WasUpdated = true`, `totalUpdates++`.
  3. `TieKeptExisting` (lines `331-336`, `344-359`): `CandidateValue == BestValueBefore`, `WasUpdated = false`, before/after unchanged. Note: `coinBefore` interpolated at line `335` is guaranteed non-null because `bestBefore.HasValue` is true and `amount >= 1` implies a prior coin set both `dp[amount]` and `coinUsed[amount]`.
  4. `NotBetter` (lines `337-342`, `344-359`): `CandidateValue > BestValueBefore`, `WasUpdated = false`, before/after unchanged.
- **Lossless Forward & Backward Replay Proof:**
  - Every mutation of `dp` and `coinUsed` occurs exclusively at lines `319-320` and is immediately recorded in an `AlgorithmStep` capturing both `Before` and `After` values.
  - Applying every step forward (`dp[step.AmountBeingCalculated] = step.BestValueAfter; coinUsed[step.AmountBeingCalculated] = step.CoinUsedAfter`) from initial state `dp = [0, null, ..., null]`, `coinUsed = [null, ..., null]` reproduces `DpTable` and `CoinUsedTable` bit-for-bit.
  - Stepping backward (`dp[step.AmountBeingCalculated] = step.BestValueBefore; coinUsed[step.AmountBeingCalculated] = step.CoinUsedBefore`) from step `S` down to `0` losslessly restores every intermediate state and the exact initial state.
  - Verified empirically across all canonical cases and `200` randomized instances (zero replay mismatches).
- **Exact Worst-Case Trace Size & Serialization Benchmark (`Amount = 500`, `20` unique coins `1..20`):**
  - Exact step count formula: $S = \sum_{c \in C,\, c \le A} (A - c + 1)$.
  - Maximum possible step count under default limits (`MaxAmount = 500`, `MaxDenominations = 20`) occurs uniquely at $C = \{1, 2, \dots, 20\}$:
    $$S_{\max} = \sum_{c=1}^{20} (501 - c) = 20 \times 501 - \frac{20 \times 21}{2} = \mathbf{9{,}810\text{ steps}}$$
  - Measured on .NET 10 (Debug build):
    - `CoinChangeService.Solve` (`MeasuredExecutionMs`): **~7.34 ms** (`9,810` steps, `975` updates).
    - `System.Text.Json` camelCase UTF-8 serialization: **~95.2 ms**.
    - Uncompressed UTF-8 JSON payload size: **3,733,719 bytes (~3.56 MB)** (~380 bytes/step, heavily driven by verbose `explanation` strings plus `\u002B` / `\u221E` JSON escaping under `JavaScriptEncoder.Default`).
  - Recommendation: See **M-1** (explicit trace overhead documentation + optional response compression).

---

### 7. Complexity Analysis — **PASS (with Minor Documentation Gap M-1)**

Let $A$ = `targetAmount`, $n$ = number of unique denominations (`NormalizedDenominations.Count`), and $k$ = raw input denomination count:
- **Core DP Time Complexity:** $O(n \times A)$ — outer loop runs $A$ times, inner loop runs at most $n$ times with $O(1)$ work per step. Solution reconstruction runs in $O(A)$ (at most $A$ hops since $c \ge 1$). Including input deduplication and sorting, total service time is $O(k + n \log n + n \times A)$ (or $O(n \log n + n \cdot A)$ for unique inputs).
- **Core DP Space Complexity:** $O(A)$ — `dp` and `coinUsed` arrays each have length $A + 1$; reconstruction lists hold at most $A$ entries.
- **Visualization Trace Space & Payload Complexity:** $O(n \times A)$ — `Steps` stores up to $\sum_{c \le A}(A - c + 1) \le n \times A$ `AlgorithmStep` objects (~3.56 MB JSON at $A = 500, n = 20$), plus $O(k)$ temporary parsing buffers.
- **Gap (`M-1`):** `CoinChangeResult.DefaultSpaceComplexity` (`Models/CoinChangeResult.cs:16`) states only `"O(A)"` without noting the $O(n \times A)$ execution-trace memory and JSON serialization overhead.

---

### 8. Architecture & Security Check — **PASS (with Minor Finding M-5 & Observation O-6)**

- **Service Independence from MVC:** `Services/CoinChangeService.cs:1-6` imports only `System.Diagnostics`, `System.Globalization`, `AlgoVision.Models`, `AlgoVision.Options`, `AlgoVision.Services.Interfaces`, and `Microsoft.Extensions.Options`. Zero dependency on MVC, `HttpContext`, `Controller`, or `ViewModels`.
- **Thin Controller:** `Controllers/CoinChangeController.cs` contains zero DP or validation logic; `Execute` delegates directly to `ICoinChangeService.ParseAndSolve` and maps via `CoinChangeResultViewModel.FromResult`.
- **Antiforgery Protection:** `Program.cs:26-29` configures `RequestVerificationToken` header; `CoinChangeController.cs:100` enforces `[ValidateAntiForgeryToken]` on `POST /CoinChange/Execute`; `Views/CoinChange/Index.cshtml:10` emits `@Html.AntiForgeryToken()`.
- **No Stack Trace Leaks & Security Headers:**
  - `Program.cs:34-46` attaches `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, and `Referrer-Policy: strict-origin-when-cross-origin` via `Response.OnStarting` so headers persist even after `UseExceptionHandler` clears response headers.
  - `Program.cs:49-70` attaches a JSON 500 exception handler for `/CoinChange/Execute` and `/api/*` returning `ApiErrorResponseViewModel` (`status`, `message`, `requestId` only — no stack traces, even in Development).
  - `Program.cs:73-83` + `Controllers/CoinChangeController.cs:124-133` + `Views/Shared/Error.cshtml:1-14` serve a safe HTML error view containing only `RequestId` in non-Development environments, plus HSTS.

---

## Findings & Exact Fix Recommendations

### Minor Issues

#### M-1: Missing Documentation of `O(n × A)` Execution Trace Space & Serialization Overhead
- **Severity:** Minor
- **Locations:** `Models/CoinChangeResult.cs:15-16`, `Services/CoinChangeService.cs:384-385, 414-415, 448-449, 522-523`, `Program.cs:10-15`
- **Problem:** `CoinChangeResult.DefaultSpaceComplexity` reports `"O(A)"` with no note (in code comments or result metadata) that building and returning the complete `Steps` trace requires $O(n \times A)$ memory and JSON payload size (empirically **3.56 MB** uncompressed UTF-8 JSON for `A = 500, n = 20`).
- **Exact Fix:**
  1. Document the distinction explicitly in XML docs on `CoinChangeResult.DefaultSpaceComplexity` / `ICoinChangeService`, and consider adding a `TraceSpaceComplexity` property (`"O(n × A)"`) or updating the display string to `"O(A) DP table; O(n × A) trace"`.
  2. Optionally register `builder.Services.AddResponseCompression()` / `app.UseResponseCompression()` in `Program.cs` to shrink worst-case 3.56 MB JSON payloads by ~90%+ over the wire.

#### M-2: No Raw Input Length or Raw Token Count Cap Before `Split(',')` and Deduplication
- **Severity:** Minor
- **Locations:** `Services/CoinChangeService.cs:90-156` (`ParseAndSolve`), `Services/CoinChangeService.cs:210-254` (`ValidateAndNormalizeDenominations`), `Controllers/CoinChangeController.cs:101`
- **Problem:** `MaxDenominations = 20` is checked only *after* `denominationsInput.Split(',')` allocates all segments, parses every token into `List<int>`, and executes `.Distinct()`. A valid or malicious payload with 50,000+ repeated `"1,"` tokens is accepted (empirically verified: 50,000 duplicates returned `IsValid = true, RemovedDuplicateCount = 49999`), allowing avoidable CPU/memory amplification up to ASP.NET Core's 30 MB default request body limit.
- **Exact Fix:**
  1. Add a `[RequestSizeLimit(16_384)]` attribute to `CoinChangeController.Execute`.
  2. In `CoinChangeService`, reject excessively long raw inputs before splitting (e.g., `denominationsInput.Length > 2048` or `segments.Length > _options.MaxDenominations * 5` in `ParseAndSolve`, and `rawDenominations.Count > _options.MaxDenominations * 5` in `Solve`) with a clear validation message.

#### M-3: Int32-Overflow Numeric Strings Emit Generic Format Errors & `NumberStyles.Integer` Accepts `"-0"` / `"+N"`
- **Severity:** Minor
- **Locations:** `Services/CoinChangeService.cs:65-69, 99-104`
- **Problem:**
  - Inputs like `"99999999999999999999"` or `"-99999999999999999999"` fail `int.TryParse` safely (no crash), but report `"Please enter a valid target amount."` or `"Coin denominations must be positive integers separated by commas."` instead of the accurate range errors (`exceeded MaxAmount`, `cannot be negative`, or `cannot exceed MaxDenominationValue`).
  - `NumberStyles.Integer` accepts `"-0"` as target amount `0` (`Status = ZeroTarget`, `IsValid = true`) and leading `+` signs (`"+11"`, `"+1, +2"`).
- **Exact Fix:**
  - Parse numeric tokens using `System.Numerics.BigInteger.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out BigInteger bigVal)` (rejecting `token == "-0"` or `token.StartsWith('+')` if strict unsigned/standard digits are desired), then check `< 0`, `<= 0`, and `> _options.MaxAmount` / `> _options.MaxDenominationValue` BEFORE casting to `int`. That guarantees exact range error messages even for 100-digit numbers.

#### M-4: Duplicated Denomination Validation Logic Between `Solve` and `ParseAndSolve` + Awkward Message When Target Is Invalid
- **Severity:** Minor
- **Locations:** `Services/CoinChangeService.cs:41, 75, 106-157, 210-256`
- **Problem:**
  1. Range validation, duplicate counting, sorting, and `MaxDenominations` enforcement are implemented twice (once inline in `ParseAndSolve` lines `106-157` and once in `ValidateAndNormalizeDenominations` lines `210-256`). While currently consistent, duplicating validation rules creates drift risk during future edits.
  2. When target amount is negative or invalid (e.g., `-5` or `"abc"`) and denominations are empty, `allowEmptyDenominations` is `false` (lines `41` and `75`), emitting `"Please enter at least one denomination for a positive target."` even though the entered target is not positive.
- **Exact Fix:**
  1. Have `ParseAndSolve` focus solely on splitting and parsing tokens into `List<int>` (tracking `hasFormatError`), then delegate all domain validation and normalization to `ValidateAndNormalizeDenominations` (or a shared helper).
  2. Change the empty-denomination validation message to `"Please enter at least one coin denomination."` (or only mention `"for a positive target"` when `hasValidTarget && targetAmount > 0`).

#### M-5: Unchecked `ModelState` on Malformed JSON or Non-String JSON Properties in `CoinChangeController.Execute`
- **Severity:** Minor
- **Locations:** `Controllers/CoinChangeController.cs:101-112`, `ViewModels/CoinChangeExecuteRequest.cs:6-11`
- **Problem:** Because `CoinChangeController` inherits `Controller` without `[ApiController]` and does not inspect `ModelState.IsValid`, malformed JSON bodies or JSON requests sending a numeric `targetAmountInput` (e.g., `{"targetAmountInput": 11, "denominationsInput": "1, 2, 5"}`) fail JSON deserialization silently and pass `request = null` to `Execute`. The service then validates `(null, null)` and returns 400 BadRequest blaming *both* missing fields instead of reporting a malformed JSON payload.
- **Exact Fix:**
  - In `CoinChangeController.Execute`, check `if (!ModelState.IsValid)` before invoking `ParseAndSolve`, and return `BadRequest` with a `CoinChangeResultViewModel` containing `IsValid = false`, `Status = CoinChangeResult.StatusInvalidInput`, and a `ValidationIssue("input", "Request body must be valid JSON with string input fields.")` (without leaking internal exception text from `ModelState`).

---

### Observations (Non-Blocking Hardening & Notes)

- **O-1 (`Program.cs:20`, `Services/CoinChangeService.cs:266`):** `CoinChangeOptions` startup validation checks `o.MaxAmount >= 0`, allowing a misconfiguration of `MaxAmount = int.MaxValue` that would overflow `targetAmount + 1` in `new int?[targetAmount + 1]`. Recommend adding an upper sanity bound (e.g., `o.MaxAmount <= 10_000`) and using `checked(targetAmount + 1)`.
- **O-2 (`Services/CoinChangeService.cs:270`):** `var steps = new List<AlgorithmStep>();` uses default capacity (`0`), causing ~14 reallocations at worst case (`9,810` steps). Pre-computing `int expectedCapacity = normalizedCoins.Where(c => c <= targetAmount).Sum(c => targetAmount - c + 1);` and initializing `new List<AlgorithmStep>(expectedCapacity)` eliminates intermediate array allocations.
- **O-3 (`Services/CoinChangeService.cs:468-493`):** `ReconstructOptimalCoins` guards against exceeding `expectedCoins` hops (`hopGuard >= expectedCoins`), but could add a post-loop check `if (selectedCoins.Count != expectedCoins)` for complete invariant symmetry.
- **O-4 (`Services/CoinChangeService.cs:306, 325-341`):** `beforeText` explicitly uses `CultureInfo.InvariantCulture`, while surrounding interpolated integers use `CurrentCulture`. Wrapping explanation strings in `FormattableString.Invariant(...)` guarantees locale-independent trace output.
- **O-5 (`Services/CoinChangeService.cs:279-282, 392-420`):** When `targetAmount > 0` and `targetAmount < min(coins)` (e.g., `(3, [5, 10])`), early `break` produces `Steps = []` (`TotalSteps = 0`) with `Status = NoSolution`. Replay fidelity is still 100% exact; ensure frontend step controls handle `steps.length === 0` gracefully on `NoSolution` responses.
- **O-6 (`Program.cs:94-96`):** `IsJsonApiPath` covers `/CoinChange/Execute` and `/api`, not `/CoinChange/Health`. Adding `/CoinChange/Health` ensures consistent JSON 500 error formatting across all JSON-returning endpoints.
