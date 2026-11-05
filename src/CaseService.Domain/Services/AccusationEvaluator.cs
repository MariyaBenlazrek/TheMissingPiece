namespace CaseService.Domain.Services;

/// <summary>Pure rule: an accusation is correct when it names the solution's culprit (case-insensitive).</summary>
public static class AccusationEvaluator
{
    public static bool IsCorrect(string solution, string accusedName) =>
        !string.IsNullOrWhiteSpace(accusedName)
        && solution.Contains(accusedName.Trim(), StringComparison.OrdinalIgnoreCase);
}
