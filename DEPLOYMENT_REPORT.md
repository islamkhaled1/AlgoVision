# AlgoVision — Production Readiness & MonsterASP.NET Deployment Report

**Prepared by:** Agent 5 — DevOps & Deployment Engineer  
**Project:** AlgoVision (`AlgoVision/AlgoVision.csproj`)  
**Target Platform:** MonsterASP.NET (`https://www.monsterasp.net` — Windows Server 2025 + IIS 10)  
**Overall Deployment Readiness:** **READY FOR PRODUCTION** (Release publish generated, verified live in `Production` mode, 100% compatible with MonsterASP.NET `.NET 10` In-Process hosting)

---

## 1. Executive Summary

AlgoVision is a stateless, zero-database ASP.NET Core MVC web application targeting **`.NET 10` (`net10.0`)** with zero third-party NuGet runtime dependencies. A full `Release` build and publish (`d:\repos\AlgoVision\publish`) completed with **0 errors and 0 warnings**, producing a compact **1.452 MB** deployment package (**54 files**) containing an IIS-ready `web.config` configured for `AspNetCoreModuleV2` **In-Process** hosting (`hostingModel="inprocess"`).

The actual published binary (`d:\repos\AlgoVision\publish\AlgoVision.dll`) was launched locally under `ASPNETCORE_ENVIRONMENT=Production` and verified end-to-end across HTML rendering, health check, all 15 static assets, gzip compression, CSRF-protected `POST /CoinChange/Execute` execution, negative CSRF rejection, safe error page rendering, security headers, and blocked access to server configuration files. Every check passed cleanly, and the temporary verification process was terminated cleanly afterward.

Based on verified official **MonsterASP.NET** documentation, the platform natively supports **.NET 10** on Windows Server 2025 + IIS 10 In-Process hosting, free Let's Encrypt HTTPS/SSL, environment variable configuration via Control Panel, and four deployment methods (Visual Studio Web Deploy, FTPS/SFTP, File Manager ZIP Extract, and Git Deploy). No code or `.csproj` modifications were required.

---

## 2. Local Runtime & SDK Audit

Verified directly via `dotnet --info` and inspection of [AlgoVision.csproj](file:///d:/repos/AlgoVision/AlgoVision/AlgoVision.csproj):

| Audit Item | Observed Value |
|---|---|
| **Active .NET SDK** | `10.0.404` (Commit `2ab2854867`, MSBuild `18.9.15+2ab285486`) |
| **Installed .NET SDKs** | `9.0.306`, `10.0.404` |
| **Installed ASP.NET Core Runtimes** | `Microsoft.AspNetCore.App` `8.0.21`, `9.0.10`, `10.0.15` |
| **Installed .NET Core Runtimes** | `Microsoft.NETCore.App` `3.1.32`, `8.0.21`, `9.0.10`, `10.0.15` |
| **Host Architecture / OS** | `10.0.15` (`x64`) on Windows `10.0.26300` (`win-x64`) |
| **`global.json`** | Not present (uses latest installed SDK `10.0.404`) |
| **Project SDK & TFM** | `Microsoft.NET.Sdk.Web` / `<TargetFramework>net10.0</TargetFramework>` |
| **C# Compiler Settings** | `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>` |
| **NuGet Runtime Dependencies** | **None** (`AlgoVision.deps.json` references only `AlgoVision/1.0.0` against framework-provided `Microsoft.NETCore.App 10.0.0` & `Microsoft.AspNetCore.App 10.0.0`) |
| **`AspNetCoreHostingModel` Check** | Not required explicitly in `.csproj` — .NET 10 Web SDK automatically emits `hostingModel="inprocess"` in `publish/web.config`. `AlgoVision.csproj` was kept untouched. |

---

## 3. Production Configuration Audit

Inspected [Program.cs](file:///d:/repos/AlgoVision/AlgoVision/Program.cs), [appsettings.json](file:///d:/repos/AlgoVision/AlgoVision/appsettings.json), [appsettings.Development.json](file:///d:/repos/AlgoVision/AlgoVision/appsettings.Development.json), [CoinChangeOptions.cs](file:///d:/repos/AlgoVision/AlgoVision/Options/CoinChangeOptions.cs), [CoinChangeController.cs](file:///d:/repos/AlgoVision/AlgoVision/Controllers/CoinChangeController.cs), [_Layout.cshtml](file:///d:/repos/AlgoVision/AlgoVision/Views/Shared/_Layout.cshtml), [Error.cshtml](file:///d:/repos/AlgoVision/AlgoVision/Views/Shared/Error.cshtml), and [.gitignore](file:///d:/repos/AlgoVision/.gitignore):

### 3.1 Configuration Files & Startup Validation
- **`appsettings.json`**:
  - Logging defaults: `Default = "Information"`, `Microsoft.AspNetCore = "Warning"` (clean production noise level).
  - `AllowedHosts = "*"` (compatible with temporary `*.runasp.net` / `*.tryasp.net` and custom domains; may optionally be tightened in production via environment variable).
  - Computational guardrails under `CoinChange`: `MaxAmount = 500`, `MaxDenominations = 20`, `MaxDenominationValue = 1000000`.
  - **Fail-fast validation**: `Program.cs` binds `CoinChangeOptions` with `.Validate(o => o.MaxAmount >= 0 && o.MaxDenominations > 0 && o.MaxDenominationValue > 0, ...).ValidateOnStart()`, ensuring invalid environment variable overrides fail immediately at startup rather than at request time.
- **`appsettings.Development.json`**: Included in publish output by default SDK rules, but ignored whenever `ASPNETCORE_ENVIRONMENT=Production` is active. Contains no secrets.
- **`.gitignore`**: Already excludes `publish/` (line 29), `appsettings.*.local.json`, and `secrets.json`.

### 3.2 Production Middleware & Hardening (`Program.cs`)
- **Global Security Headers** (applied via `context.Response.OnStarting` so even error and static responses include them):
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `Referrer-Policy: strict-origin-when-cross-origin`
- **CSRF / Antiforgery Protection**:
  - `AddAntiforgery` configured with header name `RequestVerificationToken` and `SuppressXFrameOptionsHeader = true` (preventing duplicate `X-Frame-Options` headers).
  - Enforced via `[ValidateAntiForgeryToken]` on `POST /CoinChange/Execute`.
- **Safe Error Handling (Zero Stack-Trace Exposure)**:
  - JSON endpoints (`/CoinChange/Execute`, `/CoinChange/Health`, `/api/*`): `UseExceptionHandler` returns HTTP 500 JSON `ApiErrorResponseViewModel` (`status: "ServerError"`, generic message, `requestId`).
  - HTML pages in non-Development (`!app.Environment.IsDevelopment()`): `UseExceptionHandler("/CoinChange/Error")` renders [Error.cshtml](file:///d:/repos/AlgoVision/AlgoVision/Views/Shared/Error.cshtml) with `[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]` and a safe Request ID only.
- **Transport Security (HSTS & HTTPS)**:
  - `app.UseHsts()` is automatically enabled when `ASPNETCORE_ENVIRONMENT` is not `Development`.
  - `Program.cs` intentionally does not hardcode `app.UseHttpsRedirection()`, delegating TLS termination and HTTP-to-HTTPS redirection cleanly to IIS / MonsterASP.NET **Domains & HTTPS** (which avoids redirect-loop or local HTTP probe issues behind reverse proxies). Enable HTTPS redirection in MonsterASP.NET once Let's Encrypt SSL is bound.
- **Response Compression**:
  - `AddResponseCompression(options => options.EnableForHttps = true)` + `app.UseResponseCompression()` compresses dynamic responses and static assets served via `app.UseStaticFiles()`.
- **Static Assets & External Dependencies**:
  - Bootstrap 5.3.3 (`wwwroot/lib/bootstrap/bootstrap.min.css`) and Lucide Icons (`wwwroot/lib/lucide/lucide.min.js`) are **locally self-hosted** — zero dependency on third-party JS/CSS CDNs for layout or icons.
  - All local CSS/JS references in `_Layout.cshtml` use `asp-append-version="true"` for deterministic cache-busting on deployments.
  - Only Google Fonts (`fonts.googleapis.com` / `fonts.gstatic.com`) is loaded externally for typography (`Space Grotesk`, `Inter`, `JetBrains Mono`), with graceful CSS fallback fonts if blocked.
- **Stateless Architecture (Zero Database Dependency)**:
  - `ICoinChangeService` is registered as scoped in-memory computation (`CoinChangeService`).
  - No SQL Server, MySQL, PostgreSQL, Redis, EF Core migrations, or persistent file writes are required.

---

## 4. Release Publish Execution & Output Inventory

### 4.1 Exact Command Executed
```powershell
dotnet publish d:\repos\AlgoVision\AlgoVision\AlgoVision.csproj -c Release -o d:\repos\AlgoVision\publish
```

**Result:** Exit code `0` (0 warnings, 0 errors).

```text
  Determining projects to restore...
  All projects are up-to-date for restore.
  AlgoVision -> d:\repos\AlgoVision\AlgoVision\bin\Release\net10.0\AlgoVision.dll
  AlgoVision -> d:\repos\AlgoVision\publish\
```

### 4.2 Publish Directory Summary (`d:\repos\AlgoVision\publish`)

| Metric | Verified Measurement |
|---|---|
| **Total Files** | **54** |
| **Total Size** | **1,522,326 bytes** (**1,486.65 KB** / **1.452 MB**) |
| **Root Application Files** | **9 files** (515,089 bytes / 503.02 KB) |
| **`wwwroot/` Files** | **45 files** (1,007,237 bytes / 983.63 KB) = **15 original assets** + 15 `.br` + 15 `.gz` pre-compressed files |

#### Root Files Inventory
| File | Size (Bytes) | Purpose |
|---|---:|---|
| `AlgoVision.dll` | 191,488 | Compiled Release ASP.NET Core application assembly |
| `AlgoVision.exe` | 162,304 | Windows native apphost launcher |
| `AlgoVision.pdb` | 57,148 | Release symbol file |
| `AlgoVision.deps.json` | 424 | Dependency manifest (framework-only, zero third-party packages) |
| `AlgoVision.runtimeconfig.json` | 491 | .NET 10 runtime & Server GC configuration |
| `AlgoVision.staticwebassets.endpoints.json` | 102,201 | .NET 10 static web assets endpoint manifest |
| `appsettings.json` | 251 | Production baseline configuration |
| `appsettings.Development.json` | 228 | Development configuration (inactive in Production) |
| `web.config` | 554 | IIS 10 `AspNetCoreModuleV2` In-Process configuration |

#### Static Assets Inventory (`publish\wwwroot\`)
All **15** expected source static assets are present (each accompanied by SDK-generated `.br` and `.gz` pre-compressed files, totaling 45 files under `wwwroot\`):

- **CSS (5 files):** `css\base.css` (5,734 B), `css\components.css` (30,215 B), `css\responsive.css` (5,266 B), `css\tokens.css` (9,885 B), `css\visualizer.css` (25,389 B)
- **JavaScript (7 files):** `js\api-client.js` (4,387 B), `js\app.js` (16,919 B), `js\dp-table-renderer.js` (16,970 B), `js\playback-engine.js` (6,374 B), `js\theme-init.js` (590 B), `js\theme-manager.js` (2,148 B), `js\ui-controller.js` (33,265 B)
- **Images (1 file):** `images\favicon.svg` (1,325 B)
- **Local Vendor Libraries (2 files):** `lib\bootstrap\bootstrap.min.css` (232,803 B), `lib\lucide\lucide.min.js` (358,106 B)

### 4.3 Generated `web.config` Inspection
Verified verbatim from [publish/web.config](file:///d:/repos/AlgoVision/publish/web.config):

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" arguments=".\AlgoVision.dll" stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout" hostingModel="inprocess" />
    </system.webServer>
  </location>
</configuration>
<!--ProjectGuid: 202AEAC2-73B1-4670-B960-7B9488B7C9B5-->
```

**Verification Notes:**
- Uses `AspNetCoreModuleV2` with `hostingModel="inprocess"` (recommended high-performance IIS 10 mode on MonsterASP.NET).
- `stdoutLogEnabled="false"` (safe production default; prevents unbounded log growth).
- `processPath="dotnet" arguments=".\AlgoVision.dll"` executes framework-dependent against the host's .NET 10 runtime.

### 4.4 Generated `AlgoVision.runtimeconfig.json` Inspection
Verified verbatim from [publish/AlgoVision.runtimeconfig.json](file:///d:/repos/AlgoVision/publish/AlgoVision.runtimeconfig.json):

```json
{
  "runtimeOptions": {
    "tfm": "net10.0",
    "frameworks": [
      {
        "name": "Microsoft.NETCore.App",
        "version": "10.0.0"
      },
      {
        "name": "Microsoft.AspNetCore.App",
        "version": "10.0.0"
      }
    ],
    "configProperties": {
      "System.GC.Server": true,
      "System.Reflection.Metadata.MetadataUpdater.IsSupported": false,
      "System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization": false
    }
  }
}
```

---

## 5. Live Production Binary Startup Verification

The published binary was launched directly from `d:\repos\AlgoVision\publish` in **Production** mode on port `5095`:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet d:\repos\AlgoVision\publish\AlgoVision.dll --urls http://localhost:5095
```

### 5.1 Observed Startup Output
```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5095
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: D:\repos\AlgoVision\publish
```
- **Standard Error (`stderr`):** Empty (0 errors, 0 warnings).

### 5.2 Live HTTP Verification Matrix

| Check | Request | Observed Result | Status |
|---|---|---|---|
| **Home Page HTML & Branding** | `GET /` | HTTP `200`, `text/html; charset=utf-8`; contains `"AlgoVision"`, `"Developed by Islam Khaled"`, and hidden `__RequestVerificationToken` input | **PASS** |
| **Security Headers (HTML)** | `GET /` | `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin` | **PASS** |
| **Health Endpoint** | `GET /CoinChange/Health` | HTTP `200`, `application/json; charset=utf-8`, body `{"status":"healthy","service":"AlgoVision"}`, plus all 3 security headers | **PASS** |
| **Static Assets (All 15 files)** | `GET /css/*` (5), `/js/*` (7), `/lib/bootstrap/bootstrap.min.css`, `/lib/lucide/lucide.min.js`, `/images/favicon.svg` | All 15 returned HTTP `200` with exact byte lengths (`9,885 B` tokens.css, `16,919 B` app.js, `232,803 B` bootstrap.min.css, `358,106 B` lucide.min.js, `1,325 B` favicon.svg, etc.) and valid MIME types (`text/css`, `text/javascript`, `image/svg+xml`) | **PASS** |
| **Response Compression** | `GET /css/components.css` (`Accept-Encoding: gzip`) | HTTP `200`, `Content-Encoding: gzip` | **PASS** |
| **DP Execution (Valid CSRF)** | `POST /CoinChange/Execute` (`11` / `1, 2, 5`) with session cookie + `RequestVerificationToken` header | HTTP `200` JSON: `isValid=true`, `minimumCoins=3`, `selectedCoins=[5, 5, 1]`, `totalSteps=28` | **PASS** |
| **CSRF Enforcement (Missing Token)** | `POST /CoinChange/Execute` without antiforgery token | HTTP `400` Bad Request (rejected cleanly) | **PASS** |
| **Safe Error Page** | `GET /CoinChange/Error` | HTTP `200`, `text/html; charset=utf-8`; safe message + Request ID; no stack trace (`StackTrace` / `at AlgoVision.` absent); all 3 security headers present | **PASS** |
| **Config/Binary Exposure Block** | `GET /appsettings.json`, `GET /web.config`, `GET /AlgoVision.dll` | All returned HTTP `404` Not Found | **PASS** |
| **Process Cleanup** | `Stop-Process` + `Get-NetTCPConnection -LocalPort 5095` | Temporary `dotnet` process (PID `9172`) terminated cleanly; port `5095` completely released | **PASS** |

---

## 6. MonsterASP.NET Platform Compatibility Assessment

Grounded strictly in verified official MonsterASP.NET documentation (`https://www.monsterasp.net`):

| Capability | AlgoVision Requirement | MonsterASP.NET Verified Support | Compatibility |
|---|---|---|---|
| **OS & Web Server** | Windows / IIS or Kestrel | Windows Server 2025 + IIS 10 (`AspNetCoreModuleV2`) | **Full Match** |
| **.NET Runtime** | `.NET 10` (`net10.0`) | Supports **.NET 11, .NET 10, .NET 9, .NET 8** (plus .NET Framework 4.x); selectable in Control Panel under **Websites → [Your Website] → Scripting** | **Full Match** |
| **Hosting Model** | `hostingModel="inprocess"` (already emitted in `publish/web.config`) | IIS 10 In-Process (default & recommended) and Out-of-Process | **Full Match** |
| **Static Assets (`wwwroot`)** | `wwwroot/` subfolder inside app root | Remote document root is `\wwwroot`; uploading `publish/*` into `\wwwroot` preserves `AlgoVision.dll`, `web.config`, and `\wwwroot\wwwroot\*` static files cleanly | **Full Match** |
| **HTTPS / SSL** | Production HTTPS + `app.UseHsts()` | Automated free **Let's Encrypt** SSL certificates (with auto-renewal, TLS 1.3, HTTP/3) via Control Panel **Domains & HTTPS** for custom domains and `*.runasp.net` / `*.tryasp.net` subdomains | **Full Match** |
| **Environment Variables** | `ASPNETCORE_ENVIRONMENT=Production` + optional `CoinChange__*` | Managed securely in Control Panel under **Websites → [Your Website] → Scripting → Environment variables** (supports `__` nested keys) | **Full Match** |
| **Deployment Workflows** | Standard ASP.NET Core publish output | Supports Visual Studio Web Deploy (MSDeploy), FTPS/SFTP, File Manager ZIP Extract, and GitHub Git Deploy | **Full Match** |
| **Database** | **None required** (stateless in-memory solver) | Optional MSSQL / MySQL / PostgreSQL available but unnecessary | **Zero Dependency** |

**Limitation Check:** No compatibility blockers or workarounds are required. Framework-dependent `.NET 10` deployment (`1.452 MB`) works directly on MonsterASP.NET once the site's runtime is set to **.NET 10**.

---

## 7. Required & Optional Environment Variables

Configure these in the MonsterASP.NET Control Panel under **Websites → [Your Website] → Scripting → Environment variables**, then click **Restart application** so changes take effect:

| Variable Name | Requirement | Default (from `appsettings.json`) | Purpose & Valid Values |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | **Recommended (Production)** | `Production` (ASP.NET Core default when unset) | Explicitly set to `Production` so HSTS (`UseHsts`), safe error pages (`/CoinChange/Error`), and production logging are guaranteed active and `appsettings.Development.json` is not loaded. |
| `CoinChange__MaxAmount` | Optional | `500` | Maximum allowed target amount (integer `>= 0`). Uses double underscore (`__`) for nested `CoinChange:MaxAmount` binding. |
| `CoinChange__MaxDenominations` | Optional | `20` | Maximum allowed unique coin denominations (integer `> 0`). |
| `CoinChange__MaxDenominationValue` | Optional | `1000000` | Maximum allowed single coin denomination value (integer `> 0`). |
| `AllowedHosts` | Optional (Hardening) | `*` | Semicolon-delimited host allowlist (e.g., `algovision.runasp.net` or `yourdomain.com;www.yourdomain.com`) to restrict accepted `Host` headers. |

> **Important:** Because `Program.cs` enforces `.ValidateOnStart()` on `CoinChangeOptions`, setting invalid values (e.g., negative `CoinChange__MaxAmount` or non-positive `CoinChange__MaxDenominations`) will intentionally halt startup with a configuration validation error.

---

## 8. Step-by-Step Deployment Instructions (MonsterASP.NET)

### 8.1 Pre-Deployment Setup (One-Time in MonsterASP.NET Control Panel)
1. Sign in to your MonsterASP.NET Control Panel and open **Websites → [Your Website]**.
2. Go to **Scripting** and select **`.NET 10`** as the website runtime.
3. Go to **Scripting → Environment variables**, add `ASPNETCORE_ENVIRONMENT` = `Production` (plus any optional `CoinChange__*` overrides), and save.
4. Go to **Domains & HTTPS** and enable the free **Let's Encrypt SSL** certificate for your `*.runasp.net` / `*.tryasp.net` subdomain or custom domain (and enable HTTPS redirection at the hosting level).

> **Critical Directory Mapping Note:**  
> On MonsterASP.NET, the website application root directory is named `\wwwroot`. When deploying manually (FTPS/SFTP or ZIP), upload the **contents inside** `d:\repos\AlgoVision\publish\` directly into remote `\wwwroot\`, **not** the outer `publish` folder itself and **not** only the inner `publish\wwwroot` folder.  
> The resulting remote layout must be:
> ```text
> \wwwroot\
> ├── AlgoVision.dll
> ├── AlgoVision.exe
> ├── AlgoVision.deps.json
> ├── AlgoVision.runtimeconfig.json
> ├── AlgoVision.staticwebassets.endpoints.json
> ├── appsettings.json
> ├── web.config
> └── wwwroot\
>     ├── css\     (5 CSS files + .br/.gz)
>     ├── images\  (favicon.svg + .br/.gz)
>     ├── js\      (7 JS files + .br/.gz)
>     └── lib\     (bootstrap + lucide + .br/.gz)
> ```

---

### 8.2 Option A (Recommended): Visual Studio Web Deploy (MSDeploy)
Best option for clean, repeatable updates — automatically handles IIS app recycling, incremental file sync, and avoids DLL file locks.

1. In MonsterASP.NET Control Panel, open **Websites → [Your Website] → Deploy → Visual Studio access**.
2. Enable **WebDeploy** and download the `.publishSettings` profile file (keep this file local and **never commit it to Git**).
3. Open `d:\repos\AlgoVision\AlgoVision.sln` in Visual Studio.
4. Right-click the **`AlgoVision`** project → **Publish** → **Import Profile** → select the downloaded `.publishSettings` file.
5. Verify Configuration is set to **Release** and Target Framework is **`net10.0`** (Framework-Dependent).
6. Click **Publish**. Visual Studio builds, safely recycles the IIS app pool, and deploys directly into remote `\wwwroot`.
7. *(Optional CI/CD)*: The Web Deploy profile settings can also be wired into GitHub Actions secrets for automated pushes.

---

### 8.3 Option B: FTPS / SFTP Upload (FileZilla / WinSCP) with `app_offline.htm`
Use this when uploading the already-generated `d:\repos\AlgoVision\publish\` folder manually without Visual Studio.

1. In MonsterASP.NET Control Panel, go to **Websites → [Your Website] → Deploy → FTP/SFTP access** to retrieve your host, port, and credentials.
2. **Prevent IIS DLL file locks** using either method:
   - **Option 1 (`app_offline.htm`):** Upload a small (< 512 KB) self-contained HTML maintenance file named `app_offline.htm` (inline CSS only, no external `/css/...` links) into remote `\wwwroot\`. IIS `AspNetCoreModuleV2` gracefully shuts down `AlgoVision.dll` and unlocks all binaries.
   - **Option 2 (Control Panel):** Click **Stop** on your website in the MonsterASP.NET Control Panel dashboard.
3. Connect via FTPS/SFTP and upload **all contents** of `d:\repos\AlgoVision\publish\*` into remote `\wwwroot\`, overwriting previous files.
4. **Bring the site back online:** Delete `app_offline.htm` from remote `\wwwroot\` (or click **Start** in the Control Panel). The next HTTP request restarts `AlgoVision.dll` cleanly.

---

### 8.4 Option C: Control Panel File Manager ZIP Upload & Extract
Fastest browser-only method (no FTP client or Visual Studio required).

1. From PowerShell on your local workstation, compress the **contents** of `d:\repos\AlgoVision\publish\` (note the trailing `\*` so `web.config` and `AlgoVision.dll` sit at the root of the ZIP):
   ```powershell
   Compress-Archive -Path d:\repos\AlgoVision\publish\* -DestinationPath d:\repos\AlgoVision\AlgoVision-publish.zip -Force
   ```
2. In MonsterASP.NET Control Panel, **Stop** the site (or place `app_offline.htm` in `\wwwroot\`).
3. Open **File Manager**, navigate into `\wwwroot\`, upload `AlgoVision-publish.zip`, and click **Extract** inside `\wwwroot\`.
4. Delete `AlgoVision-publish.zip` (and `app_offline.htm` if used), then **Start** / **Restart** the site.
5. Remove the temporary local `d:\repos\AlgoVision\AlgoVision-publish.zip` file afterward so archives are not left in the workspace.

---

### 8.5 Option D: Git Deploy (GitHub Integration)
1. Push the AlgoVision repository to a public or private GitHub repository (confirm `publish/` remains excluded via `.gitignore`).
2. In MonsterASP.NET Control Panel, open **Websites → [Your Website] → Git deploy** (or **Deploy from a GitHub repository**).
3. Authorize GitHub, select the repository and deployment branch, and specify the web project path (`AlgoVision/AlgoVision.csproj`) so the server builds and runs `dotnet publish` on the MVC web app (not the test project under `Tests/AlgoVision.Tests`).
4. Trigger deployment and verify the live site; if a subsequent redeploy encounters locked DLLs, stop the site or temporarily place `app_offline.htm` before re-syncing.

---

### 8.6 Post-Deployment Smoke Verification Checklist
After deploying, verify these live URLs against your production HTTPS domain (`https://<your-domain>`):

1. `GET https://<your-domain>/CoinChange/Health` → HTTP `200`, JSON `{"status":"healthy","service":"AlgoVision"}`.
2. `GET https://<your-domain>/` → HTTP `200`, valid Let's Encrypt HTTPS padlock, AlgoVision UI loads cleanly in Dark/Night mode with icons (Lucide) and layout (Bootstrap) intact.
3. Browser DevTools → Network tab: confirm `/css/tokens.css`, `/js/app.js`, `/lib/bootstrap/bootstrap.min.css`, `/lib/lucide/lucide.min.js`, `/images/favicon.svg` all load HTTP `200` with zero console errors.
4. Click **Visualize** with `11` / `1, 2, 5` → confirms `POST /CoinChange/Execute` returns HTTP `200`, minimum `3` coins (`5 + 5 + 1`), animated DP table and playback trace function smoothly.
5. Verify response headers include `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, and `Strict-Transport-Security` (over HTTPS).
6. Confirm `https://<your-domain>/appsettings.json` and `https://<your-domain>/web.config` are blocked (HTTP `404`).

### 8.7 Startup Troubleshooting (Only If Needed)
If the hosted site ever returns HTTP `500.30` (ASP.NET Core app failed to start):
1. Verify **.NET 10** is selected under **Websites → [Your Website] → Scripting**.
2. Verify `AlgoVision.dll` and `web.config` sit directly inside remote `\wwwroot\` (not nested inside `\wwwroot\publish\`).
3. Temporarily set `stdoutLogEnabled="true"` in remote `\wwwroot\web.config`, ensure folder `\wwwroot\logs\` exists, restart the site, inspect the generated stdout log, then immediately revert `stdoutLogEnabled="false"` after diagnosing.

---

## 9. Security & Authentication Boundary

- **Zero Secrets Stored or Requested:** No MonsterASP.NET account passwords, FTP/SFTP credentials, `.publishSettings` files, SSL private keys, or GitHub tokens were requested, handled, or written anywhere in source code, `d:\repos\AlgoVision\publish`, or this report.
- **No Unauthorized External Deployment:** All verification was performed strictly locally against `d:\repos\AlgoVision\publish`. No external connection or remote modification to any MonsterASP.NET account was attempted.
- **Remaining User Actions Requiring MonsterASP.NET Login:**
  1. Log in to your MonsterASP.NET Control Panel (`https://www.monsterasp.net`).
  2. Select **.NET 10** under **Websites → [Your Website] → Scripting**.
  3. Add `ASPNETCORE_ENVIRONMENT=Production` under **Scripting → Environment variables**.
  4. Deploy `d:\repos\AlgoVision\publish\*` using Option A (Web Deploy), B (FTPS/SFTP), C (ZIP Extract), or D (Git Deploy).
  5. Enable free Let's Encrypt HTTPS under **Domains & HTTPS** and run the Section 8.6 smoke verification checklist.


---

## 9. Live MonsterASP.NET Production Deployment Verification (Final)

AlgoVision was subsequently built cleanly in `Release` mode (after removing Night Mode and updating all GitHub links to `https://github.com/islamkhaled1/AlgoVision`) and deployed to **MonsterASP.NET** via encrypted **FTPS (explicit TLS with `PROT P`)** into `/wwwroot` using `app_offline.htm` lifecycle protection (preserving `.well-known`; `appsettings.Development.json` excluded; zero credentials saved in the repository).

- **Live Production URL:** [https://algovision.runasp.net](https://algovision.runasp.net) (`http://algovision.runasp.net` automatically redirects to HTTPS with `Strict-Transport-Security: max-age=2592000`)
- **Files Uploaded:** `47` files (`1,493,391` bytes)
- **Verified Live Endpoints:**
  - `GET https://algovision.runasp.net/CoinChange/Health` → `HTTP 200` `{"status":"healthy","service":"AlgoVision"}` (`X-Frame-Options: DENY`)
  - `GET https://algovision.runasp.net/` → `HTTP 200`, `Developed by Islam Khaled`, `https://github.com/islamkhaled1/AlgoVision`, zero Night Mode elements, valid `__RequestVerificationToken`
  - Static assets (`/css/*`, `/js/*`, `/lib/*`, `/images/favicon.svg`) → `8/8 HTTP 200`; removed `theme-init.js` & `theme-manager.js` → `HTTP 404`
  - `POST https://algovision.runasp.net/CoinChange/Execute` (with CSRF cookie + header):
    - `11 / [1, 2, 5]` → `HTTP 200` (`OptimalSolutionFound`, `min=3`, `[5, 5, 1]`, `28` steps)
    - `6 / [1, 3, 4]` → `HTTP 200` (`OptimalSolutionFound`, `min=2`, `[3, 3]`, `13` steps)
    - `7 / [2, 4]` → `HTTP 200` (`NoSolution`, `min=null`, `10` steps)
    - `0 / [1, 2, 5]` → `HTTP 200` (`ZeroTarget`, `min=0`, `0` steps)
    - `-5 / [1, 2]` → `HTTP 400` (`InvalidInput`, `1` validation error)
  - `GET https://algovision.runasp.net/CoinChange/Error` → `HTTP 200` safe Dark Mode error view without stack trace
