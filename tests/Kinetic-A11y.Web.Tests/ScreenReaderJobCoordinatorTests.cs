using Kinetic;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Kinetic.Tests;

public sealed class ScreenReaderJobCoordinatorTests
{
    [Fact]
    public async Task CreateJobsAsync_IsIdempotentAndIncludesOnlySuccessfullyScannedPages()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DiscoveryDbContext>()
            .UseSqlite(connection)
            .Options;
        var factory = new TestDbContextFactory(options);
        var runId = Guid.NewGuid();

        await using (var db = factory.CreateDbContext())
        {
            await db.Database.EnsureCreatedAsync();
            db.DiscoveryRuns.Add(new DiscoveryRun
            {
                Id = runId,
                RootUrl = "https://example.test/",
                ScanScreenReader = true
            });
            db.PageQualityResults.AddRange(
                new PageQualityResult
                {
                    DiscoveryRunId = runId,
                    Url = "https://example.test/eligible",
                    AccessibilityEnabled = true,
                    AccessibilityScore = 100
                },
                new PageQualityResult
                {
                    DiscoveryRunId = runId,
                    Url = "https://example.test/failed",
                    AccessibilityEnabled = true
                },
                new PageQualityResult
                {
                    DiscoveryRunId = runId,
                    Url = "https://example.test/disabled",
                    AccessibilityEnabled = false,
                    AccessibilityScore = 100
                });
            await db.SaveChangesAsync();
        }

        var coordinator = new ScreenReaderJobCoordinator(factory);
        await coordinator.CreateJobsAsync(runId, CancellationToken.None);
        await coordinator.CreateJobsAsync(runId, CancellationToken.None);

        await using var resultDb = factory.CreateDbContext();
        var job = Assert.Single(await resultDb.ScreenReaderJobs.ToListAsync());
        Assert.Equal("https://example.test/eligible", job.PageUrl);
        Assert.Equal(ScreenReaderRunStatus.Pending,
            (await resultDb.DiscoveryRuns.SingleAsync(x => x.Id == runId)).ScreenReaderStatus);
    }

    [Fact]
    public async Task CreateJobsAsync_WhenScreenReaderIsDisabled_PersistsDisabledState()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DiscoveryDbContext>()
            .UseSqlite(connection)
            .Options;
        var factory = new TestDbContextFactory(options);
        var runId = Guid.NewGuid();

        await using (var db = factory.CreateDbContext())
        {
            await db.Database.EnsureCreatedAsync();
            db.DiscoveryRuns.Add(new DiscoveryRun
            {
                Id = runId,
                RootUrl = "https://example.test/"
            });
            await db.SaveChangesAsync();
        }

        await new ScreenReaderJobCoordinator(factory).CreateJobsAsync(runId, CancellationToken.None);

        await using var resultDb = factory.CreateDbContext();
        Assert.Equal(ScreenReaderRunStatus.Disabled,
            (await resultDb.DiscoveryRuns.SingleAsync(x => x.Id == runId)).ScreenReaderStatus);
    }

    private sealed class TestDbContextFactory(DbContextOptions<DiscoveryDbContext> options)
        : IDbContextFactory<DiscoveryDbContext>
    {
        public DiscoveryDbContext CreateDbContext() => new(options);

        public Task<DiscoveryDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}
