using Microsoft.EntityFrameworkCore;

namespace Kinetic;

/// <summary>Keeps a discovery run active until its persisted screen-reader jobs reach terminal states.</summary>
public sealed class ScreenReaderRunWaiter(IDbContextFactory<DiscoveryDbContext> dbFactory)
{
    public async Task WaitAsync(Guid runId, CancellationToken ct)
    {
        while (true)
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var run = await db.DiscoveryRuns.AsNoTracking().SingleOrDefaultAsync(x => x.Id == runId, ct);
            if (run is null || !run.ScanScreenReader ||
                run.ScreenReaderStatus is ScreenReaderRunStatus.Disabled or ScreenReaderRunStatus.Completed or
                    ScreenReaderRunStatus.Unavailable or ScreenReaderRunStatus.Cancelled)
            {
                return;
            }

            var unfinished = await db.ScreenReaderJobs.AnyAsync(x => x.DiscoveryRunId == runId &&
                (x.Status == ScreenReaderJobStatus.Pending || x.Status == ScreenReaderJobStatus.Running), ct);
            if (!unfinished)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        }
    }
}
