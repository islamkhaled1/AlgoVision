using AlgoVision.Models;

namespace AlgoVision.Services.Interfaces;

/// <summary>
/// Domain service contract for validating inputs and solving the Coin Change problem
/// using bottom-up dynamic programming with full step-by-step execution traces.
/// </summary>
public interface ICoinChangeService
{
    /// <summary>
    /// Validates and solves the Coin Change problem from a strongly typed domain input.
    /// </summary>
    CoinChangeResult Solve(CoinChangeInput input);

    /// <summary>
    /// Parses raw user inputs, validates all domain and computational constraints,
    /// and solves the Coin Change problem.
    /// </summary>
    CoinChangeResult ParseAndSolve(string? targetAmountInput, string? denominationsInput);
}
