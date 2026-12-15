namespace Kinetic;

/// <summary>Describes the kind of durable virtual screen-reader work item.</summary>
public enum ScreenReaderJobKind { GenericPage, CriticalFlow }

/// <summary>Describes a durable virtual screen-reader job state.</summary>
public enum ScreenReaderJobStatus { Pending, Running, Passed, Failed, Unavailable, Cancelled }

/// <summary>Describes the result state for one WCAG criterion check.</summary>
public enum ScreenReaderCheckStatus { Passed, Failed, Skipped, ManualReview, NotApplicable, NotExecuted, Unavailable }

/// <summary>Stores one leased virtual screen-reader job.</summary>
public sealed class ScreenReaderJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiscoveryRunId { get; set; }
    public DiscoveryRun? DiscoveryRun { get; set; }
    public required string PageUrl { get; set; }
    public ScreenReaderJobKind Kind { get; set; } = ScreenReaderJobKind.GenericPage;
    public string SuiteId { get; set; } = "generic";
    public ScreenReaderJobStatus Status { get; set; } = ScreenReaderJobStatus.Pending;
    public int AttemptCount { get; set; }
    public string? LeaseOwner { get; set; }
    public long? LeaseExpiresUnixMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorCode { get; set; }
    public ScreenReaderTestResult? Result { get; set; }
}

/// <summary>Stores validated page or critical-flow screen-reader evidence.</summary>
public sealed class ScreenReaderTestResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DiscoveryRunId { get; set; }
    public Guid ScreenReaderJobId { get; set; }
    public ScreenReaderJob? Job { get; set; }
    public required string PageUrl { get; set; }
    public ScreenReaderJobStatus Status { get; set; }
    public int? Score { get; set; }
    public long DurationMilliseconds { get; set; }
    public string Engine { get; set; } = "Guidepup Virtual Screen Reader";
    public string? EngineVersion { get; set; }
    public string? BrowserVersion { get; set; }
    public string Transcript { get; set; } = "";
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ScreenReaderCriterionResult> Criteria { get; set; } = [];
    public List<ScreenReaderArtifact> Artifacts { get; set; } = [];
}

/// <summary>Stores one WCAG criterion check and its bounded expected/actual evidence.</summary>
public sealed class ScreenReaderCriterionResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScreenReaderTestResultId { get; set; }
    public ScreenReaderTestResult? Result { get; set; }
    public required string CriterionId { get; set; }
    public required string Level { get; set; }
    public ScreenReaderCheckStatus Status { get; set; }
    public required string TestId { get; set; }
    public string? Expected { get; set; }
    public string? Actual { get; set; }
    public string? Message { get; set; }
    public string? Target { get; set; }
}

/// <summary>Stores a restricted artifact produced by a virtual screen-reader job.</summary>
public sealed class ScreenReaderArtifact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScreenReaderTestResultId { get; set; }
    public ScreenReaderTestResult? Result { get; set; }
    public required string Kind { get; set; }
    public required string RelativePath { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
}
