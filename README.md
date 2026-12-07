# AlgoVision — Interactive Coin Change Algorithm Visualizer

**Understand Algorithms. Visualize Every Step.**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)](https://learn.microsoft.com/aspnet/core/mvc/overview)
[![Tests](https://img.shields.io/badge/xUnit%20Tests-100%2F100%20Passing-10B981)](#running-tests)
[![Live Demo](https://img.shields.io/badge/Live%20Demo-algovision.runasp.net-38BDF8)](https://algovision.runasp.net)

**Live Demo:** [https://algovision.runasp.net](https://algovision.runasp.net)  
**Repository:** [https://github.com/islamkhaled1/AlgoVision](https://github.com/islamkhaled1/AlgoVision)

---

## Overview & Purpose

**AlgoVision** is an interactive web application built with **ASP.NET Core MVC (.NET 10)** that visualizes the **Minimum Coin Change** problem using **Bottom-Up Dynamic Programming**.

Rather than showing only a final number or running a disconnected frontend simulation, AlgoVision executes the real bottom-up Dynamic Programming algorithm on the server, captures every state transition as a lossless structured trace, and animates that exact trace step by step in the browser. It is designed for computer science students, educators, and engineers who want to inspect how optimal subproblem values evolve, see why greedy heuristics can fail, and follow predecessor backtracking in real time.

---

## Key Features

- **Real Backend Dynamic Programming Engine:** Computes the optimal minimum coin count, detects unreachable targets explicitly, handles base case `0`, normalizes and deduplicates denominations deterministically, and reconstructs the exact optimal coin set in isolated C# services.
- **Synchronized Interactive DP Table (`dp[0..A]`):** Displays every amount index, computed coin count, unreachable cells (`∞`), active cell (`x`), predecessor cell (`x - c`), newly improved cells, target state, and the optimal backtracking path inside an overflow-safe horizontally scrollable container.
- **Granular Playback Controls:** Includes **Play**, **Pause**, **Previous Step**, **Next Step**, **Restart**, **Skip to Final**, **Reset**, interactive timeline scrubbing with checkpoint snapshots, **0.25× – 8×** speed controls, and keyboard navigation (`←` / `→`).
- **Live Execution Step Inspector:** Synchronizes with every transition to show the current amount `x`, coin `c`, predecessor `dp[x - c]`, candidate `dp[x - c] + 1`, before/after best values, decision badge (`Improved`, `TieKeptExisting`, `NotBetter`, `PredecessorUnreachable`), and a human-readable explanation.
- **Results Dashboard & Backtracking Trail:** Presents KPI cards for Minimum Coins, Selected Coins (with grouped counts), Target Amount, Algorithm Status, Time Complexity (`O(n × A)`), Space Complexity (`O(A)`), real `Stopwatch`-measured server execution time, and the visual reconstruction hop chain (`11 − [1] → 10 − [5] → 5 − [5] → 0`).
- **Curated Presets & Educational Guide:** One-click examples including **Classic Change** (`11 / 1, 2, 5`), **Greedy Trap** (`6 / 1, 3, 4`), **No Solution** (`7 / 2, 4`), **Zero Target** (`0 / 1, 2, 5`), and **Non-Canonical 63** (`63 / 1, 5, 10, 21, 25`), paired with an 8-part interactive DP guide.
- **Polished Dark Mode & Responsive Layout:** Crafted with a deep-navy Dark Mode palette (`#0B1020`, `#151E33`, `#8B5CF6`, `#38BDF8`), WCAG AAA text/code contrast, accessible ARIA semantics, `prefers-reduced-motion` support, and responsive layouts across Desktop, Laptop, Tablet, and Mobile viewports.
- **Stateless & Secure by Design:** Zero database dependency, antiforgery CSRF validation (`RequestVerificationToken`), security headers (`X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`), raw input length/token guards, response compression, and safe error handling without stack-trace exposure.

---

## Technologies & Tools

| Category | Stack |
|---|---|
| **Backend** | C#, ASP.NET Core MVC, .NET 10 (`net10.0`), Built-in Dependency Injection, `System.Text.Json`, Options Pattern (`IOptions<CoinChangeOptions>`), Antiforgery Middleware, Response Compression |
| **Frontend** | Razor Views (`.cshtml`), HTML5, Modular Custom CSS3 Design Tokens, Customized Bootstrap 5.3.3 (vendored locally), Modular Vanilla JavaScript, Lucide Icons 0.469.0 (vendored locally), Google Fonts (`Space Grotesk`, `Inter`, `JetBrains Mono`) |
| **Testing** | xUnit (`2.9.3`), `Microsoft.AspNetCore.Mvc.Testing` (`10.0.15`), Independent BFS Shortest-Path & Brute-Force DFS Oracles, Lossless Forward/Backward Trace Verifier |
| **Hosting** | MonsterASP.NET (Windows Server 2025, IIS 10 In-Process, .NET 10, HTTPS) |

---

## System Architecture

AlgoVision follows a clean, layered **ASP.NET Core MVC** architecture where the Dynamic Programming domain logic is completely decoupled from web controllers and views:

```text
Browser (Razor Views + Modular Vanilla JS)
   │  GET /                         → Renders page, presets & antiforgery token
   │  POST /CoinChange/Execute      → JSON payload + RequestVerificationToken header
   ▼
Controllers/CoinChangeController.cs  (Thin MVC controller: routing, CSRF, HTTP status codes)
   │  DI: ICoinChangeService
   ▼
Services/CoinChangeService.cs        (Pure domain logic: validation, DP solver, backtracking, trace)
   │  Uses: Models/* & Options/CoinChangeOptions
   ▼
ViewModels/CoinChangeResultViewModel (Strongly typed camelCase JSON contract returned to UI)
```

### Architectural Highlights
- **Single Source of Truth:** JavaScript never duplicates or recalculates the Coin Change algorithm; it strictly renders and replays delta transitions (`bestValueBefore` ↔ `bestValueAfter`, `coinUsedBefore` ↔ `coinUsedAfter`) returned by the backend.
- **Safe DOM Construction:** Dynamic UI nodes are created using `document.createElement` and `textContent` (no unsafe `innerHTML` injection).
- **Predictable Playback Lifecycle:** A dedicated playback engine enforces a single active timer with strict cleanup across pause, speed changes, seeks, resets, and new submissions.

### Project Structure

```text
AlgoVision/
├── AlgoVision.sln
├── AlgoVision/
│   ├── AlgoVision.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Properties/launchSettings.json
│   ├── Options/CoinChangeOptions.cs
│   ├── Models/
│   │   ├── AlgorithmStep.cs
│   │   ├── CoinChangeInput.cs
│   │   ├── CoinChangeResult.cs
│   │   ├── CoinCountItem.cs
│   │   ├── ReconstructionHop.cs
│   │   └── ValidationIssue.cs
│   ├── ViewModels/
│   │   ├── ApiErrorResponseViewModel.cs
│   │   ├── CoinChangeExamplePreset.cs
│   │   ├── CoinChangeExecuteRequest.cs
│   │   ├── CoinChangeInputViewModel.cs
│   │   ├── CoinChangePageViewModel.cs
│   │   ├── CoinChangeResultViewModel.cs
│   │   ├── ErrorViewModel.cs
│   │   └── HealthStatusViewModel.cs
│   ├── Services/
│   │   ├── Interfaces/ICoinChangeService.cs
│   │   └── CoinChangeService.cs
│   ├── Controllers/CoinChangeController.cs
│   ├── Views/
│   │   ├── Shared/_Layout.cshtml
│   │   ├── Shared/Error.cshtml
│   │   └── CoinChange/Index.cshtml
│   └── wwwroot/
│       ├── css/ (tokens.css, base.css, components.css, visualizer.css, responsive.css)
│       ├── js/  (api-client.js, dp-table-renderer.js, playback-engine.js, ui-controller.js, app.js)
│       ├── images/favicon.svg
│       └── lib/ (bootstrap/bootstrap.min.css, lucide/lucide.min.js)
└── Tests/
    └── AlgoVision.Tests/
        ├── CoinChangeServiceTests.cs
        ├── CoinChangeOracleCrossCheckTests.cs
        ├── CoinChangeIntegrationTests.cs
        └── TestHelpers/CoinChangeTraceVerifier.cs
```

---

## Algorithm & Complexity Analysis

### Problem Definition
Given a non-negative target amount $A$ and positive integer coin denominations $C = \{c_1, c_2, \dots, c_n\}$ (each usable unlimited times), find the minimum number of coins whose values sum to $A$, or determine that $A$ cannot be formed.

### Bottom-Up DP Recurrence
- **Initialization:**
  - `dp[0] = 0` (zero coins are needed to form amount `0`)
  - `dp[x] = null` (`∞`, unreachable) for all `1 <= x <= A`
- **Transition:** Sort and deduplicate $C$ ascending. For each amount $x = 1 \dots A$ and each coin $c \in C$ with $c \le x$:
  $$\text{dp}[x] = \min\big(\text{dp}[x],\; \text{dp}[x - c] + 1\big) \quad \text{whenever } \text{dp}[x - c] \ne \infty$$
- **Overflow Safety & Determinism:** Unreachable states use nullable integers (`int?` in C#, `null` in JSON) instead of `int.MaxValue` arithmetic. Strict `<` updates ensure deterministic tie-breaking and minimal state mutations.

### Solution Reconstruction
Alongside `dp[x]`, a parallel array `coinUsed[x]` records the denomination `c` responsible for achieving `dp[x]`. When `dp[A]` is reachable, AlgoVision backtracks from `remaining = A` down to `0` by subtracting `coinUsed[remaining]` at each hop:
- **Example (`A = 11`, `C = [1, 2, 5]`):** `11 − [1] → 10 − [5] → 5 − [5] → 0` → **3 coins (`5 + 5 + 1`)**

### Why Greedy Can Fail
A greedy approach always selects the largest coin $\le$ remaining amount. For **`A = 6`, `C = [1, 3, 4]`**:
- **Greedy:** `4 + 1 + 1` → **3 coins (suboptimal)**
- **Dynamic Programming:** `3 + 3` → **2 coins (optimal)**

### Time & Space Complexity

| Metric | Complexity | Notes |
|---|---|---|
| **Time Complexity** | $O(n \times A)$ | Up to $n$ unique denominations evaluated per amount $1 \dots A$ (breaks early once $c > x$). |
| **Core DP Space** | $O(A)$ | Stores `dp[0..A]` and `coinUsed[0..A]`. |
| **Visualization Trace** | $O(n \times A)$ | Recording every step for interactive replay adds trace memory/JSON overhead; mitigated by configurable bounds and HTTP response compression. |

### Configurable Input Limits (`appsettings.json`)
- `CoinChange:MaxAmount`: `500`
- `CoinChange:MaxDenominations`: `20` unique denominations
- `CoinChange:MaxDenominationValue`: `1000000`

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (verified on `.NET SDK 10.0.404`)

### Installation & Local Run

```bash
git clone https://github.com/islamkhaled1/AlgoVision.git
cd AlgoVision
dotnet restore AlgoVision.sln
dotnet run --project AlgoVision/AlgoVision.csproj
```

Open **`http://localhost:5080`** in your browser.

---

## Running Tests

AlgoVision includes a **100-test xUnit suite** covering:
- **65 unit tests** (`CoinChangeServiceTests`) validating canonical cases, greedy traps, impossible targets, zero target, duplicates, unsorted inputs, raw input guards, and configurable bounds.
- **12 oracle cross-check tests** (`CoinChangeOracleCrossCheckTests`) evaluating **824** `(amount, coinSet)` combinations against independent **BFS shortest-path** and **brute-force DFS** oracles, verifying optimality, reconstruction, and lossless forward/backward trace replay.
- **23 ASP.NET Core integration tests** (`CoinChangeIntegrationTests`) using `WebApplicationFactory<Program>` to verify HTML rendering, security headers, CSRF enforcement, camelCase JSON contracts, validation responses, and safe error handling.

```bash
dotnet test AlgoVision.sln --verbosity normal
```

---

## Build & Deployment

### Production Release Build & Publish

```bash
dotnet build AlgoVision.sln -c Release
dotnet publish AlgoVision/AlgoVision.csproj -c Release -o ./publish
```

To verify the published binary locally in Production mode:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet ./publish/AlgoVision.dll --urls http://localhost:5080
```

### Deploying to MonsterASP.NET
AlgoVision is deployed live on **MonsterASP.NET** (Windows Server 2025 + IIS 10 In-Process hosting on `.NET 10`, with zero database required):

1. Configure your MonsterASP.NET website to use the **.NET 10** runtime (**Websites → [Your Website] → Scripting**).
2. Publish locally using `dotnet publish AlgoVision/AlgoVision.csproj -c Release -o ./publish` (generates `web.config` with `AspNetCoreModuleV2` and `hostingModel="inprocess"`).
3. Upload the contents of `./publish/` (excluding `appsettings.Development.json`) into the remote `\wwwroot` directory using Visual Studio Web Deploy, encrypted FTPS/SFTP (place a temporary `app_offline.htm` while updating active binaries, then remove it), or Control Panel File Manager ZIP extract.
4. Enable free Let's Encrypt HTTPS under **Domains & HTTPS** and verify `/CoinChange/Health` returns `{"status":"healthy","service":"AlgoVision"}`.

---

## Engineering Reports

Detailed independent verification artifacts are included in the repository:
- [Algorithm Correctness Review](ALGORITHM_REVIEW_REPORT.md)
- [Automated Test Report](TEST_REPORT.md)
- [UI Quality Audit Report](UI_JUDGE_REPORT.md)
- [Deployment Report](DEPLOYMENT_REPORT.md)
- [Final Acceptance Report](FINAL_ACCEPTANCE_REPORT.md)

---

## Useful Links

- **Live Application:** [https://algovision.runasp.net](https://algovision.runasp.net)
- **GitHub Repository:** [https://github.com/islamkhaled1/AlgoVision](https://github.com/islamkhaled1/AlgoVision)
- **Health Check Endpoint:** [https://algovision.runasp.net/CoinChange/Health](https://algovision.runasp.net/CoinChange/Health)

---

## Author

**Developed by Islam Khaled**

- **GitHub Repository:** [https://github.com/islamkhaled1/AlgoVision](https://github.com/islamkhaled1/AlgoVision)
- **LinkedIn:** [https://www.linkedin.com/in/islamkhaledfouad/](https://www.linkedin.com/in/islamkhaledfouad/)
