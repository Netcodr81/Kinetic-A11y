namespace Kinetic;

/// <summary>Calculates virtual screen-reader scores from distinct failed WCAG criteria.</summary>
public static class ScreenReaderScoring
{
    /// <summary>Returns null when no assertion ran; otherwise subtracts five points per failed criterion.</summary>
    public static int? Calculate(IEnumerable<ScreenReaderCriterionResult> criteria)
    {
        var executed = criteria.Where(x => x.Status is ScreenReaderCheckStatus.Passed or ScreenReaderCheckStatus.Failed)
            .ToList();
        if (executed.Count == 0)
        {
            return null;
        }

        var failures = executed.Where(x => x.Status == ScreenReaderCheckStatus.Failed)
            .Select(x => x.CriterionId).Distinct(StringComparer.Ordinal).Count();
        return Math.Max(0, 100 - 5 * failures);
    }
}
