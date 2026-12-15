using Kinetic;

namespace Kinetic.Tests;

public sealed class ScreenReaderScoringTests
{
    [Fact]
    public void Calculate_WhenNoAutomatedChecksRan_ReturnsNull()
    {
        var criteria = new[]
        {
            Criterion("1.3.1", ScreenReaderCheckStatus.ManualReview),
            Criterion("2.4.3", ScreenReaderCheckStatus.Skipped),
            Criterion("2.4.4", ScreenReaderCheckStatus.NotExecuted)
        };

        Assert.Null(ScreenReaderScoring.Calculate(criteria));
    }

    [Fact]
    public void Calculate_WhenAutomatedChecksPass_ReturnsOneHundred()
    {
        var criteria = new[]
        {
            Criterion("2.4.2", ScreenReaderCheckStatus.Passed),
            Criterion("2.4.4", ScreenReaderCheckStatus.Passed),
            Criterion("1.3.1", ScreenReaderCheckStatus.ManualReview)
        };

        Assert.Equal(100, ScreenReaderScoring.Calculate(criteria));
    }

    [Fact]
    public void Calculate_CountsDistinctAutomatedFailuresOnly()
    {
        var criteria = new[]
        {
            Criterion("2.4.4", ScreenReaderCheckStatus.Failed),
            Criterion("2.4.4", ScreenReaderCheckStatus.Failed),
            Criterion("4.1.2", ScreenReaderCheckStatus.Failed),
            Criterion("1.3.1", ScreenReaderCheckStatus.ManualReview)
        };

        Assert.Equal(90, ScreenReaderScoring.Calculate(criteria));
    }

    [Fact]
    public void Calculate_DoesNotReturnNegativeScore()
    {
        var criteria = Enumerable.Range(1, 21)
            .Select(index => Criterion($"criterion-{index}", ScreenReaderCheckStatus.Failed));

        Assert.Equal(0, ScreenReaderScoring.Calculate(criteria));
    }

    private static ScreenReaderCriterionResult Criterion(string id, ScreenReaderCheckStatus status) => new()
    {
        CriterionId = id,
        Level = "A",
        Status = status,
        TestId = $"test-{id}"
    };
}
