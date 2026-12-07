namespace AlgoVision.Models;

/// <summary>
/// Represents a structured input validation failure tied to a logical field.
/// </summary>
public sealed class ValidationIssue
{
    public ValidationIssue()
    {
    }

    public ValidationIssue(string field, string message)
    {
        Field = field;
        Message = message;
    }

    /// <summary>
    /// Logical field identifier (e.g., "targetAmount" or "denominations").
    /// </summary>
    public string Field { get; init; } = string.Empty;

    /// <summary>
    /// Clear, user-facing validation error message.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}
