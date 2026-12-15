using Kinetic;

namespace Kinetic.Tests;

public sealed class ScreenReaderResultDisplayTests
{
    [Fact]
    public void GetJobLabel_ForGenericPage_UsesHumanReadableLabel()
    {
        var job = new ScreenReaderJob
        {
            PageUrl = "https://example.test/",
            Kind = ScreenReaderJobKind.GenericPage,
            SuiteId = "generic"
        };

        Assert.Equal("General page checks", ScreenReaderResultDisplay.GetJobLabel(job));
    }

    [Fact]
    public void GetJobLabel_ForCriticalFlow_HumanizesSuiteId()
    {
        var job = new ScreenReaderJob
        {
            PageUrl = "https://example.test/checkout",
            Kind = ScreenReaderJobKind.CriticalFlow,
            SuiteId = "checkout-flow"
        };

        Assert.Equal("Critical flow: Checkout Flow", ScreenReaderResultDisplay.GetJobLabel(job));
    }

    [Theory]
    [InlineData("generic.structure", "Heading and landmark structure")]
    [InlineData("generic.document-title", "Document title")]
    [InlineData("generic.1-3-1", "WCAG 1.3.1")]
    [InlineData("generic.customCheck", "Custom Check")]
    public void GetCheckName_UsesReadableLabel(string testId, string expected)
    {
        Assert.Equal(expected, ScreenReaderResultDisplay.GetCheckName(testId));
    }

    [Theory]
    [InlineData("1.3.1", "Info and Relationships")]
    [InlineData("2.4.2", "Page Titled")]
    public void GetCriterionName_ReturnsCriterionTitle(string criterionId, string expected)
    {
        Assert.Equal(expected, ScreenReaderResultDisplay.GetCriterionName(criterionId));
    }

    [Theory]
    [InlineData(ScreenReaderCheckStatus.ManualReview, "Manual review required")]
    [InlineData(ScreenReaderCheckStatus.NotApplicable, "Not applicable")]
    [InlineData(ScreenReaderCheckStatus.NotExecuted, "Not run")]
    public void GetCheckStatusLabel_UsesReadableStatus(
        ScreenReaderCheckStatus status,
        string expected)
    {
        Assert.Equal(expected, ScreenReaderResultDisplay.GetCheckStatusLabel(status));
    }

    [Theory]
    [InlineData(ScreenReaderCheckStatus.Passed, "border-emerald-200 bg-emerald-50 text-emerald-900")]
    [InlineData(ScreenReaderCheckStatus.ManualReview, "border-amber-200 bg-amber-50 text-amber-900")]
    [InlineData(ScreenReaderCheckStatus.Failed, "border-red-200 bg-red-50 text-red-900")]
    [InlineData(ScreenReaderCheckStatus.Unavailable, "border-slate-300 bg-slate-100 text-slate-800")]
    public void GetCheckStatusClass_UsesStatusPalette(
        ScreenReaderCheckStatus status,
        string expected)
    {
        Assert.Equal(expected, ScreenReaderResultDisplay.GetCheckStatusClass(status));
    }

    [Theory]
    [InlineData(ScreenReaderJobStatus.Passed, "border-emerald-200 bg-emerald-50 text-emerald-900")]
    [InlineData(ScreenReaderJobStatus.Failed, "border-red-200 bg-red-50 text-red-900")]
    [InlineData(ScreenReaderJobStatus.Unavailable, "border-slate-300 bg-slate-100 text-slate-800")]
    public void GetJobStatusClass_UsesStatusPalette(
        ScreenReaderJobStatus status,
        string expected)
    {
        Assert.Equal(expected, ScreenReaderResultDisplay.GetJobStatusClass(status));
    }
}
