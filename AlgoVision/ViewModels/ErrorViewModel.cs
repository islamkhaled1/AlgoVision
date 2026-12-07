namespace AlgoVision.ViewModels;

/// <summary>
/// ViewModel for rendering the safe user-facing Error page.
/// </summary>
public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
