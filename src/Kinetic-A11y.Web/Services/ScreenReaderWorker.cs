using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Kinetic;

/// <summary>Claims durable screen-reader jobs and supervises one isolated Node process at a time.</summary>
public sealed class ScreenReaderWorker(
    IDbContextFactory<DiscoveryDbContext> dbFactory,
    IOptions<ScreenReaderOptions> options,
    ScreenReaderProcessRunner processRunner,
    ScreenReaderResultMapper resultMapper,
    ScreenReaderArtifactStore artifacts,
    ILogger<ScreenReaderWorker> logger) : BackgroundService
{
    private readonly ScreenReaderOptions _options = options.Value;
    private readonly string _leaseOwner = $"{Environment.MachineName}:{Guid.NewGuid():N}";
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _activeRuns = new();

    public void CancelRun(Guid runId)
    {
        if (_activeRuns.TryGetValue(runId, out var cancellation))
        {
            cancellation.Cancel();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Virtual screen-reader worker is disabled by configuration");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await ClaimAsync(stoppingToken);
                if (job is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }

                await ExecuteJobAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Virtual screen-reader worker iteration failed");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task<ScreenReaderJob?> ClaimAsync(CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await CompleteCancelledLeasesAsync(db, now, ct);
        await CompleteExhaustedLeasesAsync(db, now, ct);
        var candidate = await db.ScreenReaderJobs.AsNoTracking()
            .Where(x => x.DiscoveryRun != null &&
                x.DiscoveryRun.Status == DiscoveryRunStatus.Running &&
                !x.DiscoveryRun.CancellationRequested &&
                (x.Status == ScreenReaderJobStatus.Pending ||
                 x.Status == ScreenReaderJobStatus.Running && x.LeaseExpiresUnixMs < now))
            .OrderBy(x => x.Id)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);
        if (candidate == Guid.Empty)
        {
            return null;
        }

        var changed = await db.ScreenReaderJobs
            .Where(x => x.Id == candidate && x.DiscoveryRun != null &&
                x.DiscoveryRun.Status == DiscoveryRunStatus.Running &&
                !x.DiscoveryRun.CancellationRequested &&
                (x.Status == ScreenReaderJobStatus.Pending ||
                 x.Status == ScreenReaderJobStatus.Running && x.LeaseExpiresUnixMs < now))
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, ScreenReaderJobStatus.Running)
                .SetProperty(x => x.LeaseOwner, _leaseOwner)
                .SetProperty(x => x.LeaseExpiresUnixMs, now + (long)_options.LeaseSeconds * 1000)
                .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                .SetProperty(x => x.StartedAt, DateTimeOffset.UtcNow), ct);
        if (changed == 0)
        {
            return null;
        }

        return await db.ScreenReaderJobs.AsNoTracking().SingleAsync(x => x.Id == candidate, ct);
    }

    private async Task ExecuteJobAsync(ScreenReaderJob job, CancellationToken stoppingToken)
    {
        var runCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        if (!_activeRuns.TryAdd(job.DiscoveryRunId, runCancellation))
        {
            runCancellation.Dispose();
            await ReleaseForRetryAsync(job, "duplicate-run-worker", "Another local worker owns this run.", stoppingToken);
            return;
        }

        var monitorCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        // The monitor task is awaited in finally before its cancellation sources are disposed.
#pragma warning disable CA2025
        var monitorTask = MonitorCancellationAsync(
            job.DiscoveryRunId, runCancellation, monitorCancellation.Token);
#pragma warning restore CA2025
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(stoppingToken);
            var run = await db.DiscoveryRuns.AsNoTracking()
                .Where(x => x.Id == job.DiscoveryRunId)
                .Select(x => new
                {
                    x.RootUrl,
                    x.Status,
                    x.ScanScreenReader,
                    x.CancellationRequested
                })
                .SingleOrDefaultAsync(stoppingToken);
            if (run is null || run.Status != DiscoveryRunStatus.Running ||
                run.CancellationRequested || !run.ScanScreenReader)
            {
                await CancelJobAsync(job, CancellationToken.None);
                return;
            }

            var rootUrl = run.RootUrl;

            try
            {
                var process = await processRunner.RunAsync(
                    job, new Uri(rootUrl, UriKind.Absolute), runCancellation.Token);
                if (process.TimedOut || process.ErrorCode is not null)
                {
                    await RetryOrUnavailableAsync(job, process.ErrorCode!, process.ErrorMessage!, stoppingToken);
                    return;
                }

                runCancellation.Token.ThrowIfCancellationRequested();
                var mapped = await resultMapper.MapAsync(job, runCancellation.Token);
                if (mapped.Result.Status == ScreenReaderJobStatus.Unavailable &&
                    ScreenReaderResultMapper.IsTransient(mapped.ErrorCode))
                {
                    await RetryOrUnavailableAsync(job, mapped.ErrorCode!, mapped.ErrorMessage!, stoppingToken);
                    return;
                }

                await CompleteAsync(job, mapped.Result, runCancellation.Token);
            }
            catch (OperationCanceledException) when (runCancellation.IsCancellationRequested)
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    await ReleaseForRetryAsync(job, "host-shutdown", "Worker stopped during host shutdown.", CancellationToken.None);
                }
                else
                {
                    await CancelJobAsync(job, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Virtual screen-reader job {JobId} failed on attempt {Attempt}",
                    job.Id, job.AttemptCount);
                var invalidResult = ex is InvalidDataException or JsonException;
                await RetryOrUnavailableAsync(job,
                    invalidResult ? "worker-invalid-result" : "worker-execution-failed",
                    invalidResult
                        ? "Virtual screen-reader worker returned an invalid result."
                        : "Virtual screen-reader worker could not complete the result.",
                    stoppingToken);
            }
        }
        finally
        {
            try
            {
                await monitorCancellation.CancelAsync();
                try
                {
                    await monitorTask;
                }
                catch (OperationCanceledException exception) when (monitorCancellation.IsCancellationRequested)
                {
                    logger.LogDebug(exception, "Cancellation monitor stopped for screen-reader run.");
                }
            }
            finally
            {
                _activeRuns.TryRemove(job.DiscoveryRunId, out _);
                monitorCancellation.Dispose();
                runCancellation.Dispose();
            }
        }
    }

    private async Task MonitorCancellationAsync(
        Guid runId,
        CancellationTokenSource runCancellation,
        CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && !runCancellation.IsCancellationRequested)
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var cancellationRequested = await db.DiscoveryRuns.AsNoTracking()
                .Where(x => x.Id == runId)
                .Select(x => (bool?)x.CancellationRequested)
                .SingleOrDefaultAsync(ct);
            if (cancellationRequested is null or true)
            {
                await runCancellation.CancelAsync();
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        }
    }

    private static async Task CompleteCancelledLeasesAsync(
        DiscoveryDbContext db,
        long now,
        CancellationToken ct)
    {
        var cancelled = await db.ScreenReaderJobs
            .Where(x => x.Status == ScreenReaderJobStatus.Running &&
                x.LeaseExpiresUnixMs < now &&
                x.DiscoveryRun != null && x.DiscoveryRun.CancellationRequested)
            .Select(x => new { x.Id, x.DiscoveryRunId })
            .ToListAsync(ct);
        foreach (var item in cancelled)
        {
            await db.ScreenReaderJobs.Where(x => x.Id == item.Id &&
                    x.Status == ScreenReaderJobStatus.Running && x.LeaseExpiresUnixMs < now)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Status, ScreenReaderJobStatus.Cancelled)
                    .SetProperty(x => x.CompletedAt, DateTimeOffset.UtcNow)
                    .SetProperty(x => x.LeaseOwner, (string?)null)
                    .SetProperty(x => x.LeaseExpiresUnixMs, (long?)null)
                    .SetProperty(x => x.ErrorCode, "run-cancelled"), ct);
        }

        foreach (var runId in cancelled.Select(x => x.DiscoveryRunId).Distinct())
        {
            await RefreshRunStatusAsync(db, runId, ct);
        }
    }

    private async Task RetryOrUnavailableAsync(
        ScreenReaderJob job,
        string code,
        string message,
        CancellationToken ct)
    {
        if (ScreenReaderResultMapper.IsTransient(code) && job.AttemptCount < _options.MaxAttempts)
        {
            await ReleaseForRetryAsync(job, code, message, ct);
            return;
        }

        await CompleteAsync(job, ScreenReaderResultMapper.CreateUnavailable(job, code, message), ct);
    }

    private async Task ReleaseForRetryAsync(
        ScreenReaderJob job,
        string code,
        string message,
        CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var cancellationRequested = await db.DiscoveryRuns.AsNoTracking()
            .Where(x => x.Id == job.DiscoveryRunId)
            .Select(x => (bool?)x.CancellationRequested)
            .SingleOrDefaultAsync(ct);
        if (cancellationRequested is null or true)
        {
            await db.ScreenReaderJobs.Where(x => x.Id == job.Id &&
                    x.Status == ScreenReaderJobStatus.Running && x.LeaseOwner == _leaseOwner)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Status, ScreenReaderJobStatus.Cancelled)
                    .SetProperty(x => x.CompletedAt, DateTimeOffset.UtcNow)
                    .SetProperty(x => x.ErrorCode, "run-cancelled")
                    .SetProperty(x => x.LeaseOwner, (string?)null)
                    .SetProperty(x => x.LeaseExpiresUnixMs, (long?)null), ct);
            await RefreshRunStatusAsync(db, job.DiscoveryRunId, ct);
            return;
        }

        await db.ScreenReaderJobs.Where(x => x.Id == job.Id &&
                x.Status == ScreenReaderJobStatus.Running && x.LeaseOwner == _leaseOwner)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, ScreenReaderJobStatus.Pending)
                .SetProperty(x => x.ErrorCode, code)
                .SetProperty(x => x.LeaseOwner, (string?)null)
                .SetProperty(x => x.LeaseExpiresUnixMs, (long?)null), ct);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Screen-reader job {JobId} released for retry ({ReasonCode}): {Message}",
                job.Id, code, message);
        }
    }

    private async Task CompleteExhaustedLeasesAsync(
        DiscoveryDbContext db,
        long now,
        CancellationToken ct)
    {
        var exhausted = await db.ScreenReaderJobs
            .Where(x => x.Status == ScreenReaderJobStatus.Running &&
                x.LeaseExpiresUnixMs < now && x.AttemptCount >= _options.MaxAttempts &&
                x.DiscoveryRun != null &&
                x.DiscoveryRun.Status == DiscoveryRunStatus.Running &&
                !x.DiscoveryRun.CancellationRequested)
            .Select(x => new { x.Id, x.DiscoveryRunId, x.PageUrl })
            .ToListAsync(ct);

        foreach (var item in exhausted)
        {
            var changed = await db.ScreenReaderJobs.Where(x => x.Id == item.Id &&
                    x.Status == ScreenReaderJobStatus.Running &&
                    x.LeaseExpiresUnixMs < now && x.AttemptCount >= _options.MaxAttempts)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Status, ScreenReaderJobStatus.Unavailable)
                    .SetProperty(x => x.CompletedAt, DateTimeOffset.UtcNow)
                    .SetProperty(x => x.LeaseOwner, (string?)null)
                    .SetProperty(x => x.LeaseExpiresUnixMs, (long?)null)
                    .SetProperty(x => x.ErrorCode, "worker-attempts-exhausted"), ct);
            if (changed == 0)
            {
                continue;
            }

            var job = new ScreenReaderJob
            {
                Id = item.Id,
                DiscoveryRunId = item.DiscoveryRunId,
                PageUrl = item.PageUrl
            };
            db.ScreenReaderTestResults.Add(ScreenReaderResultMapper.CreateUnavailable(
                job, "worker-attempts-exhausted",
                "Worker stopped before completing the configured number of attempts."));
        }

        if (exhausted.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            foreach (var runId in exhausted.Select(x => x.DiscoveryRunId).Distinct())
            {
                await RefreshRunStatusAsync(db, runId, ct);
            }
        }
    }

    private async Task CompleteAsync(ScreenReaderJob job, ScreenReaderTestResult result, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var current = await db.ScreenReaderJobs.SingleAsync(x => x.Id == job.Id, ct);
        current.Status = result.Status;
        current.ErrorCode = result.ErrorCode;
        current.LeaseOwner = null;
        current.LeaseExpiresUnixMs = null;
        current.CompletedAt = DateTimeOffset.UtcNow;
        current.Result = result;
        var quality = await db.PageQualityResults.SingleOrDefaultAsync(
            x => x.DiscoveryRunId == job.DiscoveryRunId && x.Url == job.PageUrl, ct);
        quality?.ScreenReaderScore = result.Score;

        db.ScreenReaderTestResults.Add(result);
        await db.SaveChangesAsync(ct);
        await RefreshRunStatusAsync(db, job.DiscoveryRunId, ct);
        artifacts.CleanWorkerFiles(job.DiscoveryRunId, job.Id);
    }

    private async Task CancelJobAsync(ScreenReaderJob job, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var current = await db.ScreenReaderJobs.SingleAsync(x => x.Id == job.Id, ct);
        current.Status = ScreenReaderJobStatus.Cancelled;
        current.CompletedAt = DateTimeOffset.UtcNow;
        current.LeaseOwner = null;
        current.LeaseExpiresUnixMs = null;
        await db.SaveChangesAsync(ct);
        await RefreshRunStatusAsync(db, job.DiscoveryRunId, ct);
    }

    public async Task CancelPendingJobsAsync(Guid runId, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.ScreenReaderJobs.Where(x => x.DiscoveryRunId == runId &&
                x.Status == ScreenReaderJobStatus.Pending)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, ScreenReaderJobStatus.Cancelled)
                .SetProperty(x => x.CompletedAt, DateTimeOffset.UtcNow)
                .SetProperty(x => x.ErrorCode, "run-cancelled"), ct);
    }

    private static async Task RefreshRunStatusAsync(
        DiscoveryDbContext db,
        Guid runId,
        CancellationToken ct)
    {
        var run = await db.DiscoveryRuns.SingleOrDefaultAsync(x => x.Id == runId, ct);
        if (run is null)
        {
            return;
        }

        var statuses = await db.ScreenReaderJobs.AsNoTracking()
            .Where(x => x.DiscoveryRunId == runId)
            .Select(x => x.Status)
            .ToListAsync(ct);
        if (statuses.Count == 0)
        {
            return;
        }

        if (statuses.Any(x => x is ScreenReaderJobStatus.Pending or ScreenReaderJobStatus.Running))
        {
            run.ScreenReaderStatus = ScreenReaderRunStatus.Running;
            run.CurrentActivity = $"Virtual screen-reader tests: {statuses.Count(x => x is ScreenReaderJobStatus.Passed or ScreenReaderJobStatus.Failed)} of {statuses.Count} pages completed";
        }
        else if (statuses.Any(x => x == ScreenReaderJobStatus.Cancelled))
        {
            run.ScreenReaderStatus = ScreenReaderRunStatus.Cancelled;
        }
        else
        {
            run.ScreenReaderStatus = statuses.Any(x => x == ScreenReaderJobStatus.Unavailable)
                ? ScreenReaderRunStatus.Unavailable
                : ScreenReaderRunStatus.Completed;
            var scores = await db.PageQualityResults.AsNoTracking()
                .Where(x => x.DiscoveryRunId == runId && x.ScreenReaderScore != null)
                .Select(x => x.ScreenReaderScore)
                .ToListAsync(ct);
            run.AverageScreenReaderScore = scores.Count == 0 ? null : scores.Average(x => x!.Value);
            run.CurrentActivity = null;
            if (run.Status == DiscoveryRunStatus.Running)
            {
                run.Status = DiscoveryRunStatus.Completed;
                run.CompletedAt = DateTimeOffset.UtcNow;
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
