namespace AlgoVision.ViewModels;

/// <summary>
/// Strongly typed JSON request contract for POST /CoinChange/Execute.
/// </summary>
public sealed class CoinChangeExecuteRequest
{
    public string? TargetAmountInput { get; set; }

    public string? DenominationsInput { get; set; }
}
