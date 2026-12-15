using Microsoft.EntityFrameworkCore;

namespace Kinetic;

/// <summary>Persists one generic screen-reader job for every successfully axe-scanned page.</summary>
public sealed class ScreenReaderJobCoordinator(IDbContextFactory<DiscoveryDbContext> dbFactory)
{
    public async Task CreateJobsAsync(Guid runId, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var run = await db.DiscoveryRuns.SingleAsync(x => x.Id == runId, ct);
        if (!run.ScanScreenReader)
        {
            run.ScreenReaderStatus = ScreenReaderRunStatus.Disabled;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return;
        }

        var pages = await db.PageQualityResults.AsNoTracking()
            .Where(x => x.DiscoveryRunId == runId && x.AccessibilityEnabled && x.AccessibilityScore != null)
            .OrderBy(x => x.Url)
            .Select(x => new { x.Url })
            .ToListAsync(ct);
        if (pages.Count == 0)
        {
            run.ScreenReaderStatus = ScreenReaderRunStatus.Unavailable;
            run.CurrentActivity = "Virtual screen-reader tests unavailable: no pages had a successful axe scan.";
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return;
        }

        var existingPageUrls = await db.ScreenReaderJobs.AsNoTracking()
            .Where(x => x.DiscoveryRunId == runId && x.Kind == ScreenReaderJobKind.GenericPage)
            .Select(x => x.PageUrl)
            .ToHashSetAsync(ct);
        var addedJobs = 0;
        foreach (var page in pages.Where(x => !existingPageUrls.Contains(x.Url)))
        {
            db.ScreenReaderJobs.Add(new ScreenReaderJob
            {
                DiscoveryRunId = runId,
                PageUrl = page.Url,
                Kind = ScreenReaderJobKind.GenericPage,
                SuiteId = "generic"
            });
            addedJobs++;
        }

        run.ScreenReaderStatus = addedJobs > 0
            ? ScreenReaderRunStatus.Pending
            : run.ScreenReaderStatus;
        run.CurrentActivity = addedJobs > 0
            ? $"Waiting for virtual screen-reader tests on {addedJobs} pages"
            : run.CurrentActivity;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
