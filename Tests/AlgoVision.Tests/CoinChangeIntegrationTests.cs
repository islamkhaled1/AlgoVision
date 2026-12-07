using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlgoVision.Models;
using AlgoVision.Services.Interfaces;
using AlgoVision.Tests.TestHelpers;
using AlgoVision.ViewModels;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AlgoVision.Tests;

/// <summary>
/// Full ASP.NET Core MVC HTTP pipeline integration tests using <see cref="WebApplicationFactory{TEntryPoint}"/>.
/// Verifies routing, HTML rendering, security headers, CSRF antiforgery enforcement, JSON API contracts,
/// input validation responses, and safe error handling.
/// </summary>
public sealed class CoinChangeIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false
    };

    private static readonly Regex AntiforgeryInputTagRegex = new(
        @"<input\b[^>]*\bname=""__RequestVerificationToken""[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InputValueAttributeRegex = new(
        @"\bvalue=""([^""]+)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly WebApplicationFactory<Program> _factory;

    public CoinChangeIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateNoCookieClient(WebApplicationFactory<Program>? factory = null) =>
        (factory ?? _factory).CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out var contentTypeOptions));
        Assert.Contains("nosniff", contentTypeOptions);

        Assert.True(response.Headers.TryGetValues("X-Frame-Options", out var frameOptions));
        Assert.Contains("DENY", frameOptions);

        Assert.True(response.Headers.TryGetValues("Referrer-Policy", out var referrerPolicy));
        Assert.Contains("strict-origin-when-cross-origin", referrerPolicy);
    }

    private static async Task<(string CookieHeader, string RequestVerificationToken)> FetchAntiforgeryContextAsync(
        HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string html = await response.Content.ReadAsStringAsync();
        Match inputMatch = AntiforgeryInputTagRegex.Match(html);
        Assert.True(inputMatch.Success, "Expected rendered homepage HTML to include __RequestVerificationToken input.");

        Match valueMatch = InputValueAttributeRegex.Match(inputMatch.Value);
        Assert.True(valueMatch.Success, "Expected __RequestVerificationToken input to contain a non-empty value attribute.");
        string token = WebUtility.HtmlDecode(valueMatch.Groups[1].Value);
        Assert.False(string.IsNullOrWhiteSpace(token));

        Assert.True(
            response.Headers.TryGetValues("Set-Cookie", out var setCookies),
            "Expected GET / to issue an antiforgery Set-Cookie header.");

        string cookieHeader = string.Join("; ", setCookies.Select(c => c.Split(';', 2)[0]));
        Assert.Contains(".AspNetCore.Antiforgery", cookieHeader);

        return (cookieHeader, token);
    }

    private static HttpRequestMessage CreateExecutePostRequest(
        object? payload,
        string? cookieHeader = null,
        string? requestVerificationToken = null)
    {
        string json = JsonSerializer.Serialize(payload, CamelCaseJsonOptions);
        var request = new HttpRequestMessage(HttpMethod.Post, "/CoinChange/Execute")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrEmpty(cookieHeader))
        {
            request.Headers.Add("Cookie", cookieHeader);
        }

        if (!string.IsNullOrEmpty(requestVerificationToken))
        {
            request.Headers.Add("RequestVerificationToken", requestVerificationToken);
        }

        return request;
    }

    // =========================================================================
    // 1. Homepage HTML, antiforgery token, and security headers
    // =========================================================================

    [Fact]
    public async Task GetHomePage_Returns200HtmlWithAntiforgeryTokenAndSecurityHeaders()
    {
        using HttpClient client = CreateNoCookieClient();

        using HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        string html = await response.Content.ReadAsStringAsync();
        Assert.Contains("__RequestVerificationToken", html);
        Assert.Contains("Developed by Islam Khaled", html);
        Assert.DoesNotContain("Night Mode", html);
        Assert.DoesNotContain("theme-init.js", html);
        Assert.DoesNotContain("theme-manager.js", html);
        Assert.DoesNotContain("themeNightBtn", html);

        // Verify mandatory GitHub link distinction:
        // 1) Navbar GitHub button must point to the AlgoVision repository
        Match headerMatch = Regex.Match(html, @"<header\b[^>]*>[\s\S]*?</header>", RegexOptions.IgnoreCase);
        Assert.True(headerMatch.Success, "Expected <header> element in rendered HTML.");
        string headerHtml = headerMatch.Value;
        Match navRepoLink = Regex.Match(
            headerHtml,
            @"<a\b[^>]*class=""[^""]*av-nav-repo-link[^""]*""[^>]*>",
            RegexOptions.IgnoreCase);
        Assert.True(navRepoLink.Success, "Expected navbar GitHub repository link.");
        Assert.Contains("href=\"https://github.com/islamkhaled1/AlgoVision\"", navRepoLink.Value);
        Assert.Contains("target=\"_blank\"", navRepoLink.Value);
        Assert.Contains("rel=\"noopener noreferrer\"", navRepoLink.Value);

        // 2) Footer "Developed by Islam Khaled" attribution must point to the personal GitHub profile (never the repo)
        Match footerMatch = Regex.Match(html, @"<footer\b[^>]*>[\s\S]*?</footer>", RegexOptions.IgnoreCase);
        Assert.True(footerMatch.Success, "Expected <footer> element in rendered HTML.");
        string footerHtml = footerMatch.Value;
        Match creditLink = Regex.Match(
            footerHtml,
            @"<a\b[^>]*href=""https://github\.com/islamkhaled1""[^>]*>\s*Developed by Islam Khaled\s*</a>",
            RegexOptions.IgnoreCase);
        Assert.True(creditLink.Success, "Expected footer 'Developed by Islam Khaled' to link to https://github.com/islamkhaled1.");
        Assert.Contains("target=\"_blank\"", creditLink.Value);
        Assert.Contains("rel=\"noopener noreferrer\"", creditLink.Value);
        Assert.DoesNotContain("https://github.com/islamkhaled1/AlgoVision", footerHtml);

        Match inputMatch = AntiforgeryInputTagRegex.Match(html);
        Assert.True(inputMatch.Success);
        Match valueMatch = InputValueAttributeRegex.Match(inputMatch.Value);
        Assert.True(valueMatch.Success);
        Assert.False(string.IsNullOrWhiteSpace(valueMatch.Groups[1].Value));
    }

    // =========================================================================
    // 2. Health endpoint
    // =========================================================================

    [Fact]
    public async Task GetHealth_Returns200JsonWithHealthyStatusAndAlgoVisionService()
    {
        using HttpClient client = CreateNoCookieClient();

        using HttpResponseMessage response = await client.GetAsync("/CoinChange/Health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        string rawJson = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(rawJson);
        Assert.Equal("healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("AlgoVision", doc.RootElement.GetProperty("service").GetString());

        HealthStatusViewModel? health = JsonSerializer.Deserialize<HealthStatusViewModel>(rawJson, CamelCaseJsonOptions);
        Assert.NotNull(health);
        Assert.Equal("healthy", health!.Status);
        Assert.Equal("AlgoVision", health.Service);
    }

    // =========================================================================
    // 3. CSRF / Antiforgery enforcement on POST /CoinChange/Execute
    // =========================================================================

    [Fact]
    public async Task PostExecute_WithoutAntiforgeryCookieOrHeader_Returns400BadRequest()
    {
        using HttpClient client = CreateNoCookieClient();
        using HttpRequestMessage request = CreateExecutePostRequest(new CoinChangeExecuteRequest
        {
            TargetAmountInput = "11",
            DenominationsInput = "1, 2, 5"
        });

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task PostExecute_WithCookieButMissingHeader_Returns400BadRequest()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, _) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "11", DenominationsInput = "1, 2, 5" },
            cookieHeader: cookieHeader,
            requestVerificationToken: null);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task PostExecute_WithCookieAndInvalidTokenHeader_Returns400BadRequest()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, _) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "11", DenominationsInput = "1, 2, 5" },
            cookieHeader: cookieHeader,
            requestVerificationToken: "invalid-tampered-antiforgery-token");

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task PostExecute_WithTokenHeaderButMissingCookie_Returns400BadRequest()
    {
        using HttpClient client = CreateNoCookieClient();
        (_, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "11", DenominationsInput = "1, 2, 5" },
            cookieHeader: null,
            requestVerificationToken: token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    // =========================================================================
    // 4. Valid execution JSON contract (Classic 11 / "1, 2, 5")
    // =========================================================================

    [Fact]
    public async Task PostExecute_ValidClassic11With125_Returns200ExactCamelCaseContractAndValidTrace()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "11", DenominationsInput = "1, 2, 5" },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        string rawJson = await response.Content.ReadAsStringAsync();

        // Verify exact camelCase property names on the wire.
        using (JsonDocument doc = JsonDocument.Parse(rawJson))
        {
            JsonElement root = doc.RootElement;
            string[] expectedCamelCaseKeys =
            [
                "isValid", "isSolvable", "status", "statusLabel", "targetAmount",
                "denominations", "removedDuplicateCount", "minimumCoins", "selectedCoins",
                "selectedCoinCounts", "reconstructionPath", "dpTable", "coinUsedTable",
                "steps", "totalSteps", "totalUpdates", "timeComplexity", "spaceComplexity",
                "measuredExecutionMs", "summaryMessage", "validationErrors"
            ];

            foreach (string key in expectedCamelCaseKeys)
            {
                Assert.True(root.TryGetProperty(key, out _), $"Expected camelCase property '{key}' in JSON response.");
            }

            // Also verify nested step object uses camelCase properties.
            JsonElement firstStep = root.GetProperty("steps")[0];
            Assert.Equal(1, firstStep.GetProperty("stepIndex").GetInt32());
            Assert.True(firstStep.TryGetProperty("amountBeingCalculated", out _));
            Assert.True(firstStep.TryGetProperty("coinBeingTried", out _));
            Assert.True(firstStep.TryGetProperty("predecessorAmount", out _));
            Assert.True(firstStep.TryGetProperty("bestValueBefore", out _));
            Assert.True(firstStep.TryGetProperty("bestValueAfter", out _));
            Assert.True(firstStep.TryGetProperty("wasUpdated", out _));
            Assert.True(firstStep.TryGetProperty("decisionReason", out _));
        }

        // Strongly typed camelCase deserialization & full invariant verification.
        CoinChangeResultViewModel? body = JsonSerializer.Deserialize<CoinChangeResultViewModel>(rawJson, CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.True(body!.IsValid);
        Assert.True(body.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, body.Status);
        Assert.Equal(11, body.TargetAmount);
        Assert.Equal([1, 2, 5], body.Denominations);
        Assert.Equal(3, body.MinimumCoins);
        Assert.Equal([5, 5, 1], body.SelectedCoins);
        Assert.Equal(12, body.DpTable.Count);
        Assert.Equal(28, body.Steps.Count);
        Assert.Equal(28, body.TotalSteps);
        Assert.Empty(body.ValidationErrors);

        CoinChangeTraceVerifier.VerifyTableAndTraceReplayInvariants(
            body.TargetAmount,
            body.Denominations,
            body.DpTable,
            body.CoinUsedTable,
            body.Steps,
            body.TotalSteps,
            body.TotalUpdates);
    }

    // =========================================================================
    // 5. Non-greedy 6 / "1, 3, 4"
    // =========================================================================

    [Fact]
    public async Task PostExecute_NonGreedy6With134_Returns200WithMin2AndSelected33()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "6", DenominationsInput = "1, 3, 4" },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);

        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.True(body!.IsValid);
        Assert.True(body.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusOptimalSolutionFound, body.Status);
        Assert.Equal(2, body.MinimumCoins);
        Assert.Equal([3, 3], body.SelectedCoins);
        Assert.Equal(7, body.DpTable.Count);

        CoinChangeTraceVerifier.VerifyTableAndTraceReplayInvariants(
            body.TargetAmount,
            body.Denominations,
            body.DpTable,
            body.CoinUsedTable,
            body.Steps,
            body.TotalSteps,
            body.TotalUpdates);
    }

    // =========================================================================
    // 6. Impossible 7 / "2, 4"
    // =========================================================================

    [Fact]
    public async Task PostExecute_Impossible7With24_Returns200WithNoSolution()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "7", DenominationsInput = "2, 4" },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);

        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.True(body!.IsValid);
        Assert.False(body.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusNoSolution, body.Status);
        Assert.Null(body.MinimumCoins);
        Assert.Empty(body.SelectedCoins);
        Assert.Empty(body.ReconstructionPath);
        Assert.Equal(new int?[] { 0, null, 1, null, 1, null, 2, null }, body.DpTable);

        CoinChangeTraceVerifier.VerifyTableAndTraceReplayInvariants(
            body.TargetAmount,
            body.Denominations,
            body.DpTable,
            body.CoinUsedTable,
            body.Steps,
            body.TotalSteps,
            body.TotalUpdates);
    }

    // =========================================================================
    // 7. Zero target 0 / "1, 2, 5"
    // =========================================================================

    [Fact]
    public async Task PostExecute_ZeroTarget0With125_Returns200WithZeroTargetStatus()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "0", DenominationsInput = "1, 2, 5" },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);

        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.True(body!.IsValid);
        Assert.True(body.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusZeroTarget, body.Status);
        Assert.Equal(0, body.MinimumCoins);
        Assert.Empty(body.SelectedCoins);
        Assert.Equal(new int?[] { 0 }, body.DpTable);
        Assert.Empty(body.Steps);
    }

    // =========================================================================
    // 8. Invalid inputs -> 400 BadRequest JSON with isValid: false & validationErrors
    // =========================================================================

    [Theory]
    [InlineData("-1", "1, 2, 5", "targetAmount")]
    [InlineData("501", "1, 2, 5", "targetAmount")]
    [InlineData("abc", "1, 2, 5", "targetAmount")]
    [InlineData("", "1, 2, 5", "targetAmount")]
    [InlineData("11", "0, 2", "denominations")]
    [InlineData("11", "-2, 5", "denominations")]
    [InlineData("11", "", "denominations")]
    [InlineData("11", "1,,5", "denominations")]
    [InlineData("11", "abc", "denominations")]
    public async Task PostExecute_InvalidInputs_Returns400BadRequestWithValidationErrors(
        string targetAmountInput,
        string denominationsInput,
        string expectedField)
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest
            {
                TargetAmountInput = targetAmountInput,
                DenominationsInput = denominationsInput
            },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.False(body!.IsValid);
        Assert.False(body.IsSolvable);
        Assert.Equal(CoinChangeResult.StatusInvalidInput, body.Status);
        Assert.NotEmpty(body.ValidationErrors);
        Assert.Contains(body.ValidationErrors, e => e.Field == expectedField && !string.IsNullOrWhiteSpace(e.Message));
    }

    [Fact]
    public async Task PostExecute_EmptyJsonObjectBody_Returns400BadRequestWithValidationErrors()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/CoinChange/Execute")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", cookieHeader);
        request.Headers.Add("RequestVerificationToken", token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.False(body!.IsValid);
        Assert.NotEmpty(body.ValidationErrors);
    }

    [Fact]
    public async Task PostExecute_MalformedJsonBody_Returns400BadRequestWithoutUnhandled500()
    {
        using HttpClient client = CreateNoCookieClient();
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/CoinChange/Execute")
        {
            Content = new StringContent("{not-valid-json", Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", cookieHeader);
        request.Headers.Add("RequestVerificationToken", token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
        CoinChangeResultViewModel? body = await response.Content.ReadFromJsonAsync<CoinChangeResultViewModel>(CamelCaseJsonOptions);
        Assert.NotNull(body);
        Assert.False(body!.IsValid);
        Assert.NotEmpty(body.ValidationErrors);
    }

    // =========================================================================
    // 9. Error page and unhandled API exception safety (no stack trace exposure)
    // =========================================================================

    [Fact]
    public async Task GetErrorPage_Returns200HtmlWithoutExposingStackTraces()
    {
        using HttpClient client = CreateNoCookieClient();

        using HttpResponseMessage response = await client.GetAsync("/CoinChange/Error");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        string html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Something went wrong", html);
        Assert.DoesNotContain("StackTrace", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("System.Exception", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(".cs:line", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PostExecute_WhenUnhandledExceptionOccurs_ReturnsSafeJson500WithoutStackTrace()
    {
        using WebApplicationFactory<Program> faultFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICoinChangeService>();
                services.AddScoped<ICoinChangeService, ThrowingCoinChangeService>();
            });
        });

        using HttpClient client = CreateNoCookieClient(faultFactory);
        (string cookieHeader, string token) = await FetchAntiforgeryContextAsync(client);

        using HttpRequestMessage request = CreateExecutePostRequest(
            new CoinChangeExecuteRequest { TargetAmountInput = "11", DenominationsInput = "1, 2, 5" },
            cookieHeader,
            token);

        using HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        AssertSecurityHeaders(response);

        string rawJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("SENSITIVE_INTERNAL_SECRET", rawJson);
        Assert.DoesNotContain("StackTrace", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ThrowingCoinChangeService", rawJson);

        ApiErrorResponseViewModel? error = JsonSerializer.Deserialize<ApiErrorResponseViewModel>(rawJson, CamelCaseJsonOptions);
        Assert.NotNull(error);
        Assert.Equal("ServerError", error!.Status);
        Assert.Equal("An unexpected error occurred while processing the request.", error.Message);
        Assert.False(string.IsNullOrWhiteSpace(error.RequestId));
    }

    private sealed class ThrowingCoinChangeService : ICoinChangeService
    {
        public CoinChangeResult Solve(CoinChangeInput input) =>
            throw new InvalidOperationException("SENSITIVE_INTERNAL_SECRET_SOLVE_FAILURE");

        public CoinChangeResult ParseAndSolve(string? targetAmountInput, string? denominationsInput) =>
            throw new InvalidOperationException("SENSITIVE_INTERNAL_SECRET_PARSE_FAILURE");
    }
}
