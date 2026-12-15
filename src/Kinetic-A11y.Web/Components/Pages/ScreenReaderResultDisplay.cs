using System.Globalization;
using System.Text.RegularExpressions;

namespace Kinetic;

/// <summary>Provides human-readable labels for virtual screen-reader results.</summary>
public static class ScreenReaderResultDisplay
{
    private static readonly Dictionary<string, string> CriterionNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["1.3.1"] = "Info and Relationships",
            ["1.3.2"] = "Meaningful Sequence",
            ["2.4.2"] = "Page Titled",
            ["2.4.3"] = "Focus Order",
            ["2.4.4"] = "Link Purpose (In Context)",
            ["2.4.6"] = "Headings and Labels",
            ["2.4.7"] = "Focus Visible",
            ["2.4.11"] = "Focus Not Obscured (Minimum)",
            ["3.2.1"] = "On Focus",
            ["3.3.2"] = "Labels or Instructions",
            ["4.1.2"] = "Name, Role, Value"
        };

    private static readonly Dictionary<string, string> CheckNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["generic.document-title"] = "Document title",
            ["generic.link-name"] = "Link names",
            ["generic.control-name"] = "Interactive control names",
            ["generic.structure"] = "Heading and landmark structure",
            ["generic.reading-order"] = "Meaningful reading order",
            ["generic.focus-order"] = "Keyboard focus order",
            ["generic.heading-purpose"] = "Heading purpose",
            ["generic.focus-visible"] = "Visible keyboard focus",
            ["generic.focus-not-obscured"] = "Focus not obscured",
            ["generic.focus-change"] = "Unexpected context change on focus",
            ["generic.input-labels"] = "Form instructions and labels"
        };

    private static readonly Regex CamelCaseBoundary = new(
        "([a-z0-9])([A-Z])",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    /// <summary>Returns a user-facing job label without exposing internal enum or suite identifiers.</summary>
    public static string GetJobLabel(ScreenReaderJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        return job.Kind switch
        {
            ScreenReaderJobKind.GenericPage => "General page checks",
            ScreenReaderJobKind.CriticalFlow when !string.IsNullOrWhiteSpace(job.SuiteId) &&
                !string.Equals(job.SuiteId, "generic", StringComparison.OrdinalIgnoreCase) =>
                $"Critical flow: {HumanizeIdentifier(job.SuiteId)}",
            ScreenReaderJobKind.CriticalFlow => "Critical flow",
            _ => "Screen-reader check"
        };
    }

    /// <summary>Returns the WCAG criterion's readable name, or its ID when not in the supported set.</summary>
    public static string GetCriterionName(string criterionId) =>
        CriterionNames.TryGetValue(criterionId, out var name) ? name : criterionId;

    /// <summary>Returns a readable check name while retaining stable IDs in stored results and exports.</summary>
    public static string GetCheckName(string testId)
    {
        if (CheckNames.TryGetValue(testId, out var name))
        {
            return name;
        }

        var identifier = testId.StartsWith("generic.", StringComparison.Ordinal)
            ? testId["generic.".Length..]
            : testId;
        var parts = identifier.Split(['.', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 1 && parts.All(part => part.All(char.IsDigit)))
        {
            return $"WCAG {string.Join('.', parts)}";
        }

        return HumanizeIdentifier(identifier);
    }

    /// <summary>Returns a readable status label for a single criterion result.</summary>
    public static string GetCheckStatusLabel(ScreenReaderCheckStatus status) => status switch
    {
        ScreenReaderCheckStatus.ManualReview => "Manual review required",
        ScreenReaderCheckStatus.NotApplicable => "Not applicable",
        ScreenReaderCheckStatus.NotExecuted => "Not run",
        _ => status.ToString()
    };

    /// <summary>Returns a high-contrast badge palette for a criterion status.</summary>
    public static string GetCheckStatusClass(ScreenReaderCheckStatus status) => status switch
    {
        ScreenReaderCheckStatus.Passed => "border-emerald-200 bg-emerald-50 text-emerald-900",
        ScreenReaderCheckStatus.ManualReview => "border-amber-200 bg-amber-50 text-amber-900",
        ScreenReaderCheckStatus.Failed => "border-red-200 bg-red-50 text-red-900",
        _ => "border-slate-300 bg-slate-100 text-slate-800"
    };

    /// <summary>Returns a high-contrast badge palette for a screen-reader job status.</summary>
    public static string GetJobStatusClass(ScreenReaderJobStatus status) => status switch
    {
        ScreenReaderJobStatus.Passed => "border-emerald-200 bg-emerald-50 text-emerald-900",
        ScreenReaderJobStatus.Failed => "border-red-200 bg-red-50 text-red-900",
        _ => "border-slate-300 bg-slate-100 text-slate-800"
    };

    private static string HumanizeIdentifier(string identifier)
    {
        var spaced = CamelCaseBoundary.Replace(identifier, "$1 $2");
        var words = spaced.Split(['.', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0
            ? "Screen-reader check"
            : string.Join(' ', words.Select(word => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(word.ToLowerInvariant())));
    }
}
