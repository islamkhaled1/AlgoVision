using System.Diagnostics;
using AlgoVision.Options;
using AlgoVision.Services.Interfaces;
using AlgoVision.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AlgoVision.Controllers;

/// <summary>
/// Thin MVC controller coordinating the Coin Change visualizer page, execution endpoint,
/// health check, and safe error view. All algorithm and validation logic resides in <see cref="ICoinChangeService"/>.
/// </summary>
public sealed class CoinChangeController : Controller
{
    private const int DefaultTargetAmount = 11;
    private const string DefaultDenominations = "1, 2, 5";

    private static readonly IReadOnlyList<CoinChangeExamplePreset> ExamplePresets =
    [
        new CoinChangeExamplePreset
        {
            Id = "standard-change",
            Label = "Classic Change",
            Description = "Textbook dynamic programming example demonstrating optimal minimum coin selection.",
            TargetAmount = 11,
            Denominations = "1, 2, 5",
            Tag = "Classic"
        },
        new CoinChangeExamplePreset
        {
            Id = "greedy-failure",
            Label = "Greedy Trap",
            Description = "Greedy chooses 4 + 1 + 1 (3 coins), while Dynamic Programming discovers optimal 3 + 3 (2 coins).",
            TargetAmount = 6,
            Denominations = "1, 3, 4",
            Tag = "DP vs Greedy"
        },
        new CoinChangeExamplePreset
        {
            Id = "unreachable-target",
            Label = "No Solution",
            Description = "Only even coin denominations cannot sum to an odd target amount.",
            TargetAmount = 7,
            Denominations = "2, 4",
            Tag = "Unreachable"
        },
        new CoinChangeExamplePreset
        {
            Id = "zero-target",
            Label = "Zero Target",
            Description = "Base case where target amount is 0, requiring 0 coins immediately.",
            TargetAmount = 0,
            Denominations = "1, 2, 5",
            Tag = "Base Case"
        },
        new CoinChangeExamplePreset
        {
            Id = "non-canonical-63",
            Label = "Non-Canonical 63",
            Description = "Greedy uses 6 coins (25 + 25 + 10 + 1 + 1 + 1), while DP finds 3 coins (21 + 21 + 21).",
            TargetAmount = 63,
            Denominations = "1, 5, 10, 21, 25",
            Tag = "Challenge"
        }
    ];

    private readonly ICoinChangeService _coinChangeService;
    private readonly CoinChangeOptions _options;

    public CoinChangeController(
        ICoinChangeService coinChangeService,
        IOptions<CoinChangeOptions> options)
    {
        _coinChangeService = coinChangeService ?? throw new ArgumentNullException(nameof(coinChangeService));
        _options = options?.Value ?? new CoinChangeOptions();
    }

    [HttpGet]
    public IActionResult Index()
    {
        var viewModel = new CoinChangePageViewModel
        {
            MaxAmount = _options.MaxAmount,
            MaxDenominations = _options.MaxDenominations,
            DefaultTargetAmount = DefaultTargetAmount,
            DefaultDenominations = DefaultDenominations,
            Presets = ExamplePresets,
            Input = new CoinChangeInputViewModel
            {
                TargetAmountInput = DefaultTargetAmount.ToString(),
                DenominationsInput = DefaultDenominations
            }
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Execute([FromBody] CoinChangeExecuteRequest? request)
    {
        var result = _coinChangeService.ParseAndSolve(
            request?.TargetAmountInput,
            request?.DenominationsInput);

        var response = CoinChangeResultViewModel.FromResult(result);

        return result.IsValid
            ? Ok(response)
            : BadRequest(response);
    }

    [HttpGet]
    public IActionResult Health()
    {
        return Ok(new HealthStatusViewModel
        {
            Status = "healthy",
            Service = "AlgoVision"
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var viewModel = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        };

        return View("~/Views/Shared/Error.cshtml", viewModel);
    }
}
