using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Kinetic;

/// <summary>Validates worker JSON and maps bounded data into persisted result entities.</summary>
public sealed class ScreenReaderResultMapper(
    ScreenReaderArtifactStore artifactStore,
    IOptions<ScreenReaderOptions> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly Dictionary<string, string> SupportedCriteria = new(StringComparer.Ordinal)
    {
        ["1.3.1"] = "A", ["1.3.2"] = "A", ["2.4.2"] = "A", ["2.4.3"] = "A",
        ["2.4.4"] = "A", ["2.4.6"] = "AA", ["2.4.7"] = "AA", ["2.4.11"] = "AA",
        ["3.2.1"] = "A", ["3.3.2"] = "A", ["4.1.2"] = "A"
    };

    public async Task<ScreenReaderMappedResult> MapAsync(
        ScreenReaderJob job,
        CancellationToken ct)
    {
        var resultPath = artifactStore.GetResultPath(job.DiscoveryRunId, job.Id);
        var info = new FileInfo(resultPath);
        if (!info.Exists || info.Length is <= 0 or > 1024 * 1024)
        {
            throw new InvalidDataException("Worker result is missing or exceeds the result-size limit.");
        }

        await using var stream = File.OpenRead(resultPath);
        var contract = await JsonSerializer.DeserializeAsync<WorkerResultContract>(stream, JsonOptions, ct)
            ?? throw new InvalidDataException("Worker result is empty.");
        var transcript = contract.Transcript
            ?? throw new InvalidDataException("Worker transcript is missing.");
        var checks = contract.Checks
            ?? throw new InvalidDataException("Worker checks are missing.");
        var artifacts = contract.Artifacts
            ?? throw new InvalidDataException("Worker artifacts are missing.");
        ValidateContract(contract, job, transcript, checks, artifacts);

        var mapped = new ScreenReaderTestResult
        {
            DiscoveryRunId = job.DiscoveryRunId,
            ScreenReaderJobId = job.Id,
            PageUrl = job.PageUrl,
            Status = ParseJobStatus(contract.Status),
            DurationMilliseconds = contract.DurationMilliseconds,
            Engine = contract.Engine,
            EngineVersion = contract.EngineVersion,
            BrowserVersion = contract.BrowserVersion,
            Transcript = transcript,
            ErrorCode = contract.ErrorCode,
            ErrorMessage = contract.ErrorMessage
        };

        foreach (var check in checks)
        {
            if (check is null)
            {
                throw new InvalidDataException("Worker returned an empty WCAG criterion result.");
            }

            mapped.Criteria.Add(new ScreenReaderCriterionResult
            {
                CriterionId = check.CriterionId,
                Level = check.Level,
                Status = ParseCheckStatus(check.Status),
                TestId = check.TestId,
                Expected = Limit(check.Expected, 2048),
                Actual = Limit(check.Actual, 2048),
                Message = Limit(check.Message, 2048),
                Target = Limit(check.Target, 2048)
            });
        }

        if (mapped.Status == ScreenReaderJobStatus.Unavailable)
        {
            AddUnavailableCoverage(mapped);
        }
        else
        {
            mapped.Score = ScreenReaderScoring.Calculate(mapped.Criteria);
        }

        var allowedArtifacts = new Dictionary<string, (string Kind, string ContentType)>(StringComparer.Ordinal)
        {
            ["screenshot"] = ("screenshot.png", "image/png"),
            ["trace"] = ("trace.zip", "application/zip"),
            ["video"] = ("video.webm", "video/webm"),
            ["transcript"] = ("transcript.txt", "text/plain; charset=utf-8")
        };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in artifacts)
        {
            if (item is null)
            {
                throw new InvalidDataException("Worker returned an empty artifact descriptor.");
            }

            if (string.IsNullOrWhiteSpace(item.Kind) ||
                string.IsNullOrWhiteSpace(item.Path) ||
                !allowedArtifacts.TryGetValue(item.Kind, out var allowed) ||
                !string.Equals(item.Path, allowed.Kind, StringComparison.Ordinal) ||
                !seen.Add(item.Kind))
            {
                throw new InvalidDataException("Worker returned an unsupported or duplicate artifact path.");
            }

            var artifactPath = artifactStore.GetArtifactPath(job.DiscoveryRunId, job.Id, item.Path);
            var artifactInfo = new FileInfo(artifactPath);
            if (!artifactInfo.Exists || artifactInfo.Length <= 0 || artifactInfo.Length > options.Value.MaxArtifactBytes)
            {
                throw new InvalidDataException("Worker artifact is missing or exceeds the configured size limit.");
            }

            mapped.Artifacts.Add(new ScreenReaderArtifact
            {
                Kind = item.Kind,
                RelativePath = item.Path,
                ContentType = allowed.ContentType,
                SizeBytes = artifactInfo.Length
            });
        }

        artifactStore.ValidateRunSize(job.DiscoveryRunId, options.Value.MaxRunArtifactBytes, ct);
        return new ScreenReaderMappedResult(mapped, mapped.ErrorCode, mapped.ErrorMessage);
    }

    public static bool IsTransient(string? code) => code is
        "worker-start-failed" or "worker-timeout" or "worker-process-failed" or
        "worker-execution-failed" or "navigation-server-error" or "navigation-no-response";

    public static ScreenReaderTestResult CreateUnavailable(
        ScreenReaderJob job,
        string errorCode,
        string errorMessage)
    {
        var result = new ScreenReaderTestResult
        {
            DiscoveryRunId = job.DiscoveryRunId,
            ScreenReaderJobId = job.Id,
            PageUrl = job.PageUrl,
            Status = ScreenReaderJobStatus.Unavailable,
            ErrorCode = Limit(errorCode, 128),
            ErrorMessage = Limit(errorMessage, 1000)
        };
        AddUnavailableCoverage(result);
        return result;
    }

    private static void ValidateContract(
        WorkerResultContract result,
        ScreenReaderJob job,
        string transcript,
        List<WorkerCheckContract?> checks,
        List<WorkerArtifactContract?> artifacts)
    {
        if (result.SchemaVersion != 1 ||
            result.Status is not ("passed" or "failed" or "unavailable") ||
            !string.Equals(result.PageUrl, job.PageUrl, StringComparison.Ordinal) ||
            result.Engine != "Guidepup Virtual Screen Reader" ||
            string.IsNullOrWhiteSpace(result.EngineVersion) ||
            result.EngineVersion.Length > 64 ||
            result.BrowserVersion?.Length > 64 ||
            result.DurationMilliseconds is < 0 or > 300_000 ||
            transcript.Length > 200_000 ||
            checks.Count > 100 ||
            artifacts.Count > 4 ||
            result.ErrorCode?.Length > 128 ||
            result.ErrorMessage?.Length > 1000)
        {
            throw new InvalidDataException("Worker result does not match the supported contract.");
        }

        var testIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var check in checks)
        {
            if (check is null)
            {
                throw new InvalidDataException("Worker returned an empty WCAG criterion result.");
            }

            if (string.IsNullOrWhiteSpace(check.CriterionId) ||
                !testIds.Add(check.TestId) ||
                !SupportedCriteria.TryGetValue(check.CriterionId, out var level) ||
                level != check.Level ||
                check.Status is not ("passed" or "failed" or "skipped" or "manual-review" or
                    "not-applicable" or "not-executed" or "unavailable") ||
                string.IsNullOrWhiteSpace(check.TestId) || check.TestId.Length > 128 ||
                check.Expected?.Length > 2048 || check.Actual?.Length > 2048 ||
                check.Message?.Length > 2048 || check.Target?.Length > 2048)
            {
                throw new InvalidDataException("Worker returned an invalid WCAG criterion result.");
            }
        }

        if (result.Status == "unavailable" && string.IsNullOrWhiteSpace(result.ErrorCode))
        {
            throw new InvalidDataException("Unavailable worker result has no reason code.");
        }
    }

    private static void AddUnavailableCoverage(ScreenReaderTestResult result)
    {
        foreach (var (criterion, level) in SupportedCriteria)
        {
            result.Criteria.Add(new ScreenReaderCriterionResult
            {
                CriterionId = criterion,
                Level = level,
                Status = criterion is "2.4.2" or "2.4.4" or "4.1.2"
                    ? ScreenReaderCheckStatus.Unavailable
                    : ScreenReaderCheckStatus.ManualReview,
                TestId = $"generic.{criterion.Replace('.', '-')}",
                Expected = "Run a virtual screen-reader check or perform manual review.",
                Actual = "Worker infrastructure unavailable."
            });
        }
    }

    private static ScreenReaderJobStatus ParseJobStatus(string status) => status switch
    {
        "passed" => ScreenReaderJobStatus.Passed,
        "failed" => ScreenReaderJobStatus.Failed,
        "unavailable" => ScreenReaderJobStatus.Unavailable,
        _ => throw new InvalidDataException("Worker returned an unknown result status.")
    };

    private static ScreenReaderCheckStatus ParseCheckStatus(string status) => status switch
    {
        "passed" => ScreenReaderCheckStatus.Passed,
        "failed" => ScreenReaderCheckStatus.Failed,
        "skipped" => ScreenReaderCheckStatus.Skipped,
        "manual-review" => ScreenReaderCheckStatus.ManualReview,
        "not-applicable" => ScreenReaderCheckStatus.NotApplicable,
        "not-executed" => ScreenReaderCheckStatus.NotExecuted,
        "unavailable" => ScreenReaderCheckStatus.Unavailable,
        _ => throw new InvalidDataException("Worker returned an unknown criterion status.")
    };

    private static string? Limit(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];

    private sealed class WorkerResultContract
    {
        public int SchemaVersion { get; set; }
        public string Status { get; set; } = "";
        public string PageUrl { get; set; } = "";
        public string Engine { get; set; } = "";
        public string? EngineVersion { get; set; }
        public string? BrowserVersion { get; set; }
        public long DurationMilliseconds { get; set; }
        public string? Transcript { get; set; } = "";
        public List<WorkerCheckContract?>? Checks { get; set; } = [];
        public List<WorkerArtifactContract?>? Artifacts { get; set; } = [];
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
    }

    private sealed class WorkerCheckContract
    {
        public string CriterionId { get; set; } = "";
        public string Level { get; set; } = "";
        public string Status { get; set; } = "";
        public string TestId { get; set; } = "";
        public string? Expected { get; set; }
        public string? Actual { get; set; }
        public string? Message { get; set; }
        public string? Target { get; set; }
    }

    private sealed class WorkerArtifactContract
    {
        public string Kind { get; set; } = "";
        public string Path { get; set; } = "";
    }
}

public sealed record ScreenReaderMappedResult(
    ScreenReaderTestResult Result,
    string? ErrorCode,
    string? ErrorMessage);
