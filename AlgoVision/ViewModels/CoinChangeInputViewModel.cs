namespace AlgoVision.ViewModels;

/// <summary>
/// Initial form values rendered on the Coin Change visualizer page.
/// </summary>
public sealed class CoinChangeInputViewModel
{
    public string TargetAmountInput { get; set; } = string.Empty;

    public string DenominationsInput { get; set; } = string.Empty;
}
