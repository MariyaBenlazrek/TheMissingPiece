using ProgressService.Domain.Entities;
using ProgressService.Domain.Enums;

namespace ProgressService.Domain.Services;

/// <summary>Pure score from in-memory counts. A match is the stored text containing the trimmed accused text.</summary>
public static class ProgressCalculator
{
    public static int DiscoveryPercent(InvestigationProgress progress) =>
        Percent(DiscoveryRatio(progress));

    public static int? FinalScorePercent(InvestigationProgress progress)
    {
        if (progress.Status != ProgressStatus.Completed) return null;
        var score = 0.70 * DiscoveryRatio(progress)
            + (Matches(progress.Culprit, progress.AccusedCulprit) ? 0.15 : 0)
            + (Matches(progress.Motive, progress.AccusedMotive) ? 0.15 : 0);
        return Percent(score);
    }

    private static double DiscoveryRatio(InvestigationProgress progress) =>
        ((double)progress.EvidenceDiscovered / progress.TotalEvidence
         + (double)progress.SuspectsInterviewed / progress.TotalSuspects
         + (double)progress.CluesFound / progress.TotalClues) / 3d;

    private static bool Matches(string stored, string? accused) =>
        !string.IsNullOrWhiteSpace(accused)
        && stored.Contains(accused.Trim(), StringComparison.OrdinalIgnoreCase);

    private static int Percent(double ratio) =>
        (int)Math.Round(ratio * 100, MidpointRounding.AwayFromZero);
}
