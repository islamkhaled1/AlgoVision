# AlgoVision — Interactive Coin Change Algorithm Visualizer

**Understand Algorithms. Visualize Every Step.**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)](https://learn.microsoft.com/aspnet/core/mvc/overview)
[![xUnit Tests](https://img.shields.io/badge/xUnit%20Tests-100%2F100%20Passing-10B981)](#running-tests)
[![Live Demo](https://img.shields.io/badge/Live%20Demo-algovision.runasp.net-38BDF8)](https://algovision.runasp.net)

> **Live Website:** [https://algovision.runasp.net](https://algovision.runasp.net)

---

## Overview & Purpose

**AlgoVision** is an interactive educational web application built with **ASP.NET Core MVC (.NET 10)** that visualizes the **Minimum Coin Change** problem using **Bottom-Up Dynamic Programming**.

Instead of displaying only a final answer or running an unrelated frontend simulation, AlgoVision executes the real bottom-up DP algorithm on the server, records every state transition as a compact lossless execution trace, and animates that exact trace step by step in the browser. It helps computer science students, educators, and engineers inspect how optimal subproblem states evolve, understand why greedy heuristics can fail on non-canonical coin sets, and follow predecessor backtracking in real time.

---

## Screenshots

### Desktop — Landing & Interactive DP Table Visualization
![AlgoVision Desktop Hero](docs/screenshots/desktop-hero.png)

![AlgoVision Step Inspector and Synchronized DP Table](docs/screenshots/desktop-visualizer.png)

### Mobile (`390px`) — Navigation Drawer & Greedy Trap Comparison Bar
| Mobile Navigation | Load Greedy Trap Information Bar |
| :---: | :---: |
| ![AlgoVision Mobile Navigation](docs/screenshots/mobile-nav.png) | ![AlgoVision Mobile Greedy Trap Bar](docs/screenshots/mobile-greedy-trap-bar.png) |

---

## Main Features

- **Real Backend Dynamic Programming Engine:** Computes the exact minimum coin count, explicitly handles impossible targets (`No Solution`) and base case `0`, normalizes/deduplicates denominations deterministically, and reconstructs the optimal coin combination inside isolated C# services.
- **Synchronized Interactive DP Table (`dp[0..A]`):** Displays every subproblem index, optimal coin count, unreachable states (`∞`), active cell (`x`), predecessor cell (`x − c`), newly updated cells, target cell, and optimal backtracking path inside an overflow-safe horizontally scrollable container.
- **Granular Step-by-Step Playback:** Full **Play**, **Pause**, **Previous**, **Next**, **Restart**, **Skip to Final**, **Reset**, interactive timeline scrubbing backed by periodic state checkpoints, **0.25× – 8×** speed controls, and keyboard shortcuts (`←` / `→`).
- **Live Execution Step Inspector:** Synchronizes every transition with current amount `x`, coin `c`, predecessor `dp[x − c]`, candidate `dp[x − c] + 1`, before/after best values, decision status badge (`Improved`, `TieKeptExisting`, `NotBetter`, `PredecessorUnreachable`), and a plain-English explanation.
- **Results Dashboard & Backtracking Trail:** Summary cards for Minimum Coins, Selected Coins (with grouped counts), Target Amount, Algorithm Status, Time Complexity (`O(n × A)`), Space Complexity (`O(A)`), real `Stopwatch`-measured server computation time, and the visual reconstruction chain (`11 − [1] → 10 − [5] → 5 − [5] → 0`).
- **Curated Presets & 8-Part Algorithm Guide:** Instant presets for **Classic Change** (`11 / 1, 2, 5`), **Greedy Trap** (`6 / 1, 3, 4`), **No Solution** (`7 / 2, 4`), **Zero Target** (`0 / 1, 2, 5`), and **Non-Canonical 63** (`63 / 1, 5, 10, 21, 25`), plus a structured Greedy-vs-DP counterexample bar.
- **Mobile-First Performance & Dark Mode UI:** Single cohesive deep-navy Dark Mode palette (`#0B1020`, `#151E33`, `#8B5CF6`, `#38BDF8`) verified from `320px` to `1366px+` with zero horizontal overflow, 16px+ mobile inputs (preventing iOS Safari zoom), inline 42-icon SVG sprite (zero third-party CSS/JS runtime bloat), bundled static assets with immutable caching, and WCAG AAA contrast.
- **Stateless & Hardened:** Zero database dependency, antiforgery CSRF protection (`RequestVerificationToken`), security headers (`X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`), raw input length/token guards, HTTP response compression, and safe error views with zero stack-trace exposure.

---

## Technologies & Tools

| Layer | Technologies |
|---|---|
| **Backend** | C#, ASP.NET Core MVC, .NET 10 (`net10.0`), Built-in Dependency Injection, `System.Text.Json`, Options Pattern (`IOptions<CoinChangeOptions>`), Antiforgery Middleware, Response Compression |
| **Frontend** | Razor Views (`.cshtml`), HTML5, Custom Modular CSS3 (bundled into `algovision.min.css`), Modular Vanilla JavaScript (bundled into `algovision.min.js`), Inline 42-Icon Lucide SVG Sprite (`_LucideIconsSprite.cshtml`), Async Google Fonts (`Space Grotesk`, `Inter`, `JetBrains Mono`) |
| **Testing & QA** | xUnit (`2.9.3`), `Microsoft.AspNetCore.Mvc.Testing` (`10.0.15`), Independent BFS Shortest-Path & Brute-Force DFS Oracles, Lossless Forward/Backward Trace Verifier |
| **Production Hosting** | MonsterASP.NET (Windows Server 2025, IIS 10 In-Process, .NET 10, HTTPS) |

---

## System Architecture

AlgoVision uses a clean layered **ASP.NET Core MVC** architecture that keeps Dynamic Programming logic completely independent of web controllers and views:

```text
Browser (Razor Views + Bundled Vanilla JS)
   │  GET /                         → Renders page, presets, SVG sprite & antiforgery token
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

### Engineering Guarantees
- **Single Source of Truth:** JavaScript never duplicates or recalculates the Coin Change algorithm; it strictly renders and replays delta transitions (`bestValueBefore` ↔ `bestValueAfter`, `coinUsedBefore` ↔ `coinUsedAfter`) produced by the backend.
- **Safe DOM Updates & Low Overhead:** Dynamic nodes are created with `document.createElement` and `textContent` (no `innerHTML`), DP cell clicks use single-listener event delegation, and auto-scroll calls coalesce via `requestAnimationFrame`.
- **Single-Timer Playback Safety:** The playback state machine guarantees at most one active timer with strict teardown across pause, speed changes, seeks, resets, and new submissions.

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
│   │   ├── Shared/_LucideIconsSprite.cshtml
│   │   ├── Shared/Error.cshtml
│   │   └── CoinChange/Index.cshtml
│   └── wwwroot/
│       ├── css/ (tokens.css, base.css, components.css, visualizer.css, responsive.css, algovision.min.css)
│       ├── js/  (api-client.js, dp-table-renderer.js, playback-engine.js, ui-controller.js, app.js, algovision.min.js)
│       └── images/favicon.svg
├── Tests/
│   └── AlgoVision.Tests/
│       ├── CoinChangeServiceTests.cs
│       ├── CoinChangeOracleCrossCheckTests.cs
│       ├── CoinChangeIntegrationTests.cs
│       └── TestHelpers/CoinChangeTraceVerifier.cs
└── docs/
    └── screenshots/
```

---

## Algorithm & Complexity Analysis

### Problem Definition
Given a non-negative integer target amount $A$ and positive integer denominations $C = \{c_1, c_2, \dots, c_n\}$ (each usable unlimited times), find the minimum number of coins summing to $A$, or report that no combination exists.

### Bottom-Up DP Recurrence
- **Initialization:** `dp[0] = 0`; `dp[x] = null` (`∞`, unreachable) for all $1 \le x \le A$.
- **Transition:** Deduplicate and sort $C$ ascending. For each amount $x = 1 \dots A$ and each coin $c \in C$ with $c \le x$:
  $$\text{dp}[x] = \min\big(\text{dp}[x],\; \text{dp}[x - c] + 1\big) \quad \text{whenever } \text{dp}[x - c] \ne \infty$$
- **Overflow Safety & Determinism:** Unreachable states use nullable integers (`int?` in C#, `null` in JSON) instead of `int.MaxValue` arithmetic. Strict `<` updates ensure deterministic tie-breaking and minimal state mutations.

### Solution Reconstruction
Whenever coin $c$ strictly improves `dp[x]`, the solver records `coinUsed[x] = c`. After filling the table, backtracking starts at `remaining = A` and subtracts `coinUsed[remaining]` until reaching `0`:
- **Classic Example (`A = 11`, `C = [1, 2, 5]`):** `11 − [1] → 10 − [5] → 5 − [5] → 0` → **3 coins (`5 + 5 + 1`)**.

### Why Greedy Can Fail
A greedy strategy always picks the largest coin $\le$ the remaining amount. On **`A = 6`, `C = [1, 3, 4]`**:
- **Greedy:** `4 + 1 + 1` → **3 coins (suboptimal)**
- **Dynamic Programming:** `3 + 3` → **2 coins (optimal)**

### Time & Space Complexity

| Metric | Complexity | Details |
|---|---|---|
| **Time Complexity** | $O(n \times A)$ | Evaluates up to $n$ unique denominations per subproblem $1 \dots A$ (breaks early once $c > x$). |
| **Core DP Space** | $O(A)$ | Stores `dp[0..A]` and `coinUsed[0..A]`. |
| **Visualization Trace** | $O(n \times A)$ | Recording every transition for interactive playback adds trace memory/JSON payload overhead; bounded by configurable limits and HTTP compression. |

### Configurable Input Limits (`appsettings.json`)
- `CoinChange:MaxAmount`: `500`
- `CoinChange:MaxDenominations`: `20` unique denominations
- `CoinChange:MaxDenominationValue`: `1000000`

---

## Installation & Local Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (verified on `.NET SDK 10.0.404`)

### Clone & Run Locally

```bash
git clone https://github.com/islamkhaled1/AlgoVision.git
cd AlgoVision
dotnet restore AlgoVision.sln
dotnet run --project AlgoVision/AlgoVision.csproj
```

Open **`http://localhost:5080`** in your browser.

---

## Running Tests

AlgoVision includes a **100-test xUnit suite**:
- **65 unit tests** (`CoinChangeServiceTests`) covering standard cases, greedy traps, impossible targets, zero target, duplicates, unsorted coins, raw input length/token guards, and configurable bounds.
- **12 oracle cross-check tests** (`CoinChangeOracleCrossCheckTests`) cross-checking **824** `(amount, coinSet)` pairs against independent **BFS shortest-path** and **brute-force DFS** oracles, plus lossless forward/backward trace replay verification.
- **23 integration tests** (`CoinChangeIntegrationTests`) using `WebApplicationFactory<Program>` to validate HTML rendering, security headers, CSRF enforcement, camelCase JSON contracts, Navbar/Footer link distinctions, validation errors, and safe error views.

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

Run the published binary locally in Production mode:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet ./publish/AlgoVision.dll --urls http://localhost:5080
```

### Deploying to MonsterASP.NET
AlgoVision runs on **MonsterASP.NET** (Windows Server 2025 + IIS 10 In-Process hosting on `.NET 10`, zero database required):

1. Configure your website runtime to **.NET 10** under **Websites → [Your Website] → Scripting**.
2. Generate the production package with `dotnet publish AlgoVision/AlgoVision.csproj -c Release -o ./publish` (automatically emits `web.config` with `AspNetCoreModuleV2` and `hostingModel="inprocess"`).
3. Upload the contents of `./publish/` (excluding `appsettings.Development.json`) into the remote `\wwwroot` directory via Visual Studio Web Deploy, encrypted FTPS/SFTP (use a temporary `app_offline.htm` during active updates and preserve `.well-known`), or Control Panel File Manager ZIP extract.
4. Enable free Let's Encrypt HTTPS under **Domains & HTTPS** and verify `/CoinChange/Health` returns `{"status":"healthy","service":"AlgoVision"}`.

---

## Project Links

- **Live Website:** [https://algovision.runasp.net](https://algovision.runasp.net)
- **Source Code Repository:** [https://github.com/islamkhaled1/AlgoVision](https://github.com/islamkhaled1/AlgoVision)
- **Health Check Endpoint:** [https://algovision.runasp.net/CoinChange/Health](https://algovision.runasp.net/CoinChange/Health)

### Verification Reports
- [Algorithm Correctness Review](ALGORITHM_REVIEW_REPORT.md)
- [Automated Test Report](TEST_REPORT.md)
- [UI Quality Audit Report](UI_JUDGE_REPORT.md)
- [Deployment Report](DEPLOYMENT_REPORT.md)
- [Final Acceptance Report](FINAL_ACCEPTANCE_REPORT.md)

---

## Author

**Developed by [Islam Khaled](https://github.com/islamkhaled1)**

- **GitHub Profile:** [https://github.com/islamkhaled1](https://github.com/islamkhaled1)
- **LinkedIn:** [https://www.linkedin.com/in/islamkhaledfouad/](https://www.linkedin.com/in/islamkhaledfouad/)
