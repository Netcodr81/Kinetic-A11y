using Microsoft.EntityFrameworkCore;

namespace Kinetic;

/// <summary>
/// Provides Entity Framework access to discovery runs and their persisted results.
/// </summary>
public sealed class DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options) : DbContext(options)
{
    /// <summary>Gets the website discovery runs stored in the database.</summary>
    public DbSet<DiscoveryRun> DiscoveryRuns => Set<DiscoveryRun>();

    /// <summary>Gets the PDF documents found by discovery runs.</summary>
    public DbSet<DiscoveredPdf> DiscoveredPdfs => Set<DiscoveredPdf>();

    /// <summary>Gets the accessibility scan results for crawled pages.</summary>
    public DbSet<PageAccessibilityResult> PageAccessibilityResults => Set<PageAccessibilityResult>();

    /// <summary>Gets the individual accessibility violations reported for pages.</summary>
    public DbSet<AccessibilityViolation> AccessibilityViolations => Set<AccessibilityViolation>();

    /// <summary>Gets the SEO, accessibility, and link-quality results for pages.</summary>
    public DbSet<PageQualityResult> PageQualityResults => Set<PageQualityResult>();

    /// <summary>Gets durable virtual screen-reader jobs.</summary>
    public DbSet<ScreenReaderJob> ScreenReaderJobs => Set<ScreenReaderJob>();

    /// <summary>Gets virtual screen-reader results.</summary>
    public DbSet<ScreenReaderTestResult> ScreenReaderTestResults => Set<ScreenReaderTestResult>();

    /// <summary>Gets WCAG criterion results from virtual screen-reader tests.</summary>
    public DbSet<ScreenReaderCriterionResult> ScreenReaderCriterionResults => Set<ScreenReaderCriterionResult>();

    /// <summary>Gets restricted virtual screen-reader artifacts.</summary>
    public DbSet<ScreenReaderArtifact> ScreenReaderArtifacts => Set<ScreenReaderArtifact>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PageQualityResult>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.DiscoveryRunId, x.Url }).IsUnique();
            b.HasOne(x => x.DiscoveryRun).WithMany().HasForeignKey(x => x.DiscoveryRunId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DiscoveryRun>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.RootUrl).HasMaxLength(2048);
            b.HasMany(x => x.Documents).WithOne(x => x.DiscoveryRun)
                .HasForeignKey(x => x.DiscoveryRunId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.ScreenReaderJobs).WithOne(x => x.DiscoveryRun)
                .HasForeignKey(x => x.DiscoveryRunId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ScreenReaderJob>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.PageUrl).HasMaxLength(2048);
            b.Property(x => x.LeaseOwner).HasMaxLength(128);
            b.Property(x => x.ErrorCode).HasMaxLength(128);
            b.HasIndex(x => new { x.DiscoveryRunId, x.PageUrl, x.Kind, x.SuiteId }).IsUnique();
            b.HasIndex(x => new { x.Status, x.LeaseExpiresUnixMs, x.CreatedAt });
            b.HasOne(x => x.Result).WithOne(x => x.Job).HasForeignKey<ScreenReaderTestResult>(x => x.ScreenReaderJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ScreenReaderTestResult>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.PageUrl).HasMaxLength(2048);
            b.Property(x => x.Engine).HasMaxLength(128);
            b.Property(x => x.EngineVersion).HasMaxLength(64);
            b.Property(x => x.BrowserVersion).HasMaxLength(64);
            b.Property(x => x.ErrorCode).HasMaxLength(128);
            b.HasIndex(x => new { x.DiscoveryRunId, x.PageUrl });
            b.HasOne<DiscoveryRun>().WithMany().HasForeignKey(x => x.DiscoveryRunId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Criteria).WithOne(x => x.Result).HasForeignKey(x => x.ScreenReaderTestResultId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Artifacts).WithOne(x => x.Result).HasForeignKey(x => x.ScreenReaderTestResultId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ScreenReaderCriterionResult>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.CriterionId).HasMaxLength(16);
            b.Property(x => x.Level).HasMaxLength(4);
            b.Property(x => x.TestId).HasMaxLength(128);
            b.Property(x => x.Expected).HasMaxLength(2048);
            b.Property(x => x.Actual).HasMaxLength(2048);
            b.Property(x => x.Message).HasMaxLength(2048);
            b.Property(x => x.Target).HasMaxLength(2048);
        });
        modelBuilder.Entity<ScreenReaderArtifact>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Kind).HasMaxLength(32);
            b.Property(x => x.RelativePath).HasMaxLength(512);
            b.Property(x => x.ContentType).HasMaxLength(128);
        });
        modelBuilder.Entity<DiscoveredPdf>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Url).HasMaxLength(2048);
            b.Property(x => x.SourcePageUrl).HasMaxLength(2048);
            b.HasIndex(x => new { x.DiscoveryRunId, x.Url }).IsUnique();
        });
        modelBuilder.Entity<DiscoveryRun>()
            .HasMany(x => x.AccessibilityResults).WithOne(x => x.DiscoveryRun)
            .HasForeignKey(x => x.DiscoveryRunId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PageAccessibilityResult>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Url).HasMaxLength(2048);
            b.Property(x => x.Error).HasMaxLength(2048);
            b.HasIndex(x => new { x.DiscoveryRunId, x.Url }).IsUnique();
            b.HasMany(x => x.Violations).WithOne(x => x.PageAccessibilityResult)
                .HasForeignKey(x => x.PageAccessibilityResultId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AccessibilityViolation>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.RuleId).HasMaxLength(256);
            b.Property(x => x.Impact).HasMaxLength(32);
            b.Property(x => x.HelpUrl).HasMaxLength(2048);
            b.Property(x => x.WcagLevel).HasMaxLength(8);
            b.Property(x => x.SampleTarget).HasMaxLength(1024);
            b.Property(x => x.SampleHtml).HasMaxLength(1024);
            b.Property(x => x.PreviewPath).HasMaxLength(512);
        });
    }

    /// <summary>
    /// Adds JavaScript-rendering columns to an existing SQLite discovery-runs table when absent.
    /// </summary>
    public async Task EnsureJavaScriptSchemaAsync()
    {
        await Database.OpenConnectionAsync();
        try
        {
            using var command = Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA table_info('DiscoveryRuns')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains(nameof(DiscoveryRun.RenderJavaScript)))
            {
                await Database.ExecuteSqlRawAsync("ALTER TABLE DiscoveryRuns ADD COLUMN RenderJavaScript INTEGER NOT NULL DEFAULT 0");
            }

            if (!columns.Contains(nameof(DiscoveryRun.JavaScriptWaitSeconds)))
            {
                await Database.ExecuteSqlRawAsync("ALTER TABLE DiscoveryRuns ADD COLUMN JavaScriptWaitSeconds INTEGER NOT NULL DEFAULT 2");
            }

            if (!columns.Contains(nameof(DiscoveryRun.CurrentActivity)))
            {
                await Database.ExecuteSqlRawAsync("ALTER TABLE DiscoveryRuns ADD COLUMN CurrentActivity TEXT NULL");
            }
        }
        finally { await Database.CloseConnectionAsync(); }
    }

    /// <summary>Adds the issue-preview location column to an existing accessibility violations table when absent.</summary>
    public async Task EnsureIssuePreviewSchemaAsync()
    {
        await Database.OpenConnectionAsync();
        try
        {
            using var command = Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA table_info('AccessibilityViolations')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains(nameof(AccessibilityViolation.PreviewPath)))
            {
                await Database.ExecuteSqlRawAsync("ALTER TABLE AccessibilityViolations ADD COLUMN PreviewPath TEXT NULL");
            }
        }
        finally { await Database.CloseConnectionAsync(); }
    }

    /// <summary>Adds the WCAG level column to an existing accessibility violations table when absent.</summary>
    public async Task EnsureWcagLevelSchemaAsync()
    {
        await Database.OpenConnectionAsync();
        try
        {
            using var command = Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA table_info('AccessibilityViolations')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains(nameof(AccessibilityViolation.WcagLevel)))
            {
                await Database.ExecuteSqlRawAsync("ALTER TABLE AccessibilityViolations ADD COLUMN WcagLevel TEXT NULL");
            }
        }
        finally { await Database.CloseConnectionAsync(); }
    }

    /// <summary>Creates the additive page-quality results table and its unique run/URL index if needed.</summary>
    public Task EnsureQualitySchemaAsync() => Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "PageQualityResults" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_PageQualityResults" PRIMARY KEY,
            "DiscoveryRunId" TEXT NOT NULL,
            "Url" TEXT NOT NULL,
            "AccessibilityEnabled" INTEGER NOT NULL,
            "AccessibilityScore" INTEGER NULL,
            "BestPracticesScore" INTEGER NULL,
            "BrokenLinksScore" INTEGER NULL,
            "SeoScore" INTEGER NULL,
            "IssuesJson" TEXT NOT NULL,
            "LinkCheckError" TEXT NULL,
            FOREIGN KEY ("DiscoveryRunId") REFERENCES "DiscoveryRuns" ("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_PageQualityResults_DiscoveryRunId_Url"
            ON "PageQualityResults" ("DiscoveryRunId", "Url");
        """);

    /// <summary>Adds screen-reader columns and durable job/result tables without replacing existing data.</summary>
    public async Task EnsureScreenReaderSchemaAsync()
    {
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.RunEnabled);
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.RunStatus);
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.RunAverageScore);
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.RunCancellationRequested);
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.PageEnabled);
        await EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn.PageScore);

        await Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "ScreenReaderJobs" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ScreenReaderJobs" PRIMARY KEY,
                "DiscoveryRunId" TEXT NOT NULL,
                "PageUrl" TEXT NOT NULL,
                "Kind" INTEGER NOT NULL,
                "SuiteId" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "AttemptCount" INTEGER NOT NULL,
                "LeaseOwner" TEXT NULL,
                "LeaseExpiresUnixMs" INTEGER NULL,
                "CreatedAt" TEXT NOT NULL,
                "StartedAt" TEXT NULL,
                "CompletedAt" TEXT NULL,
                "ErrorCode" TEXT NULL,
                FOREIGN KEY ("DiscoveryRunId") REFERENCES "DiscoveryRuns" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ScreenReaderJobs_DiscoveryRunId_PageUrl_Kind_SuiteId"
                ON "ScreenReaderJobs" ("DiscoveryRunId", "PageUrl", "Kind", "SuiteId");
            CREATE INDEX IF NOT EXISTS "IX_ScreenReaderJobs_Status_LeaseExpiresUnixMs_CreatedAt"
                ON "ScreenReaderJobs" ("Status", "LeaseExpiresUnixMs", "CreatedAt");
            CREATE TABLE IF NOT EXISTS "ScreenReaderTestResults" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ScreenReaderTestResults" PRIMARY KEY,
                "DiscoveryRunId" TEXT NOT NULL,
                "ScreenReaderJobId" TEXT NOT NULL,
                "PageUrl" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "Score" INTEGER NULL,
                "DurationMilliseconds" INTEGER NOT NULL,
                "Engine" TEXT NOT NULL,
                "EngineVersion" TEXT NULL,
                "BrowserVersion" TEXT NULL,
                "Transcript" TEXT NOT NULL,
                "ErrorCode" TEXT NULL,
                "ErrorMessage" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                FOREIGN KEY ("DiscoveryRunId") REFERENCES "DiscoveryRuns" ("Id") ON DELETE CASCADE,
                FOREIGN KEY ("ScreenReaderJobId") REFERENCES "ScreenReaderJobs" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ScreenReaderTestResults_ScreenReaderJobId"
                ON "ScreenReaderTestResults" ("ScreenReaderJobId");
            CREATE INDEX IF NOT EXISTS "IX_ScreenReaderTestResults_DiscoveryRunId_PageUrl"
                ON "ScreenReaderTestResults" ("DiscoveryRunId", "PageUrl");
            CREATE TABLE IF NOT EXISTS "ScreenReaderCriterionResults" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ScreenReaderCriterionResults" PRIMARY KEY,
                "ScreenReaderTestResultId" TEXT NOT NULL,
                "CriterionId" TEXT NOT NULL,
                "Level" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "TestId" TEXT NOT NULL,
                "Expected" TEXT NULL,
                "Actual" TEXT NULL,
                "Message" TEXT NULL,
                "Target" TEXT NULL,
                FOREIGN KEY ("ScreenReaderTestResultId") REFERENCES "ScreenReaderTestResults" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_ScreenReaderCriterionResults_ScreenReaderTestResultId_CriterionId"
                ON "ScreenReaderCriterionResults" ("ScreenReaderTestResultId", "CriterionId");
            CREATE TABLE IF NOT EXISTS "ScreenReaderArtifacts" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ScreenReaderArtifacts" PRIMARY KEY,
                "ScreenReaderTestResultId" TEXT NOT NULL,
                "Kind" TEXT NOT NULL,
                "RelativePath" TEXT NOT NULL,
                "ContentType" TEXT NOT NULL,
                "SizeBytes" INTEGER NOT NULL,
                FOREIGN KEY ("ScreenReaderTestResultId") REFERENCES "ScreenReaderTestResults" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_ScreenReaderArtifacts_ScreenReaderTestResultId"
                ON "ScreenReaderArtifacts" ("ScreenReaderTestResultId");
            """);
    }

    private async Task EnsureScreenReaderColumnAsync(ScreenReaderSchemaColumn column)
    {
        (string Column, string Pragma, string Alter) migration = column switch
        {
            ScreenReaderSchemaColumn.RunEnabled =>
                ("ScanScreenReader", "PRAGMA table_info('DiscoveryRuns')",
                    "ALTER TABLE \"DiscoveryRuns\" ADD COLUMN \"ScanScreenReader\" INTEGER NOT NULL DEFAULT 0"),
            ScreenReaderSchemaColumn.RunStatus =>
                ("ScreenReaderStatus", "PRAGMA table_info('DiscoveryRuns')",
                    "ALTER TABLE \"DiscoveryRuns\" ADD COLUMN \"ScreenReaderStatus\" INTEGER NOT NULL DEFAULT 0"),
            ScreenReaderSchemaColumn.RunAverageScore =>
                ("AverageScreenReaderScore", "PRAGMA table_info('DiscoveryRuns')",
                    "ALTER TABLE \"DiscoveryRuns\" ADD COLUMN \"AverageScreenReaderScore\" REAL NULL"),
            ScreenReaderSchemaColumn.RunCancellationRequested =>
                ("CancellationRequested", "PRAGMA table_info('DiscoveryRuns')",
                    "ALTER TABLE \"DiscoveryRuns\" ADD COLUMN \"CancellationRequested\" INTEGER NOT NULL DEFAULT 0"),
            ScreenReaderSchemaColumn.PageEnabled =>
                ("ScreenReaderEnabled", "PRAGMA table_info('PageQualityResults')",
                    "ALTER TABLE \"PageQualityResults\" ADD COLUMN \"ScreenReaderEnabled\" INTEGER NOT NULL DEFAULT 0"),
            ScreenReaderSchemaColumn.PageScore =>
                ("ScreenReaderScore", "PRAGMA table_info('PageQualityResults')",
                    "ALTER TABLE \"PageQualityResults\" ADD COLUMN \"ScreenReaderScore\" INTEGER NULL"),
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, null)
        };

        await Database.OpenConnectionAsync();
        try
        {
            using var command = Database.GetDbConnection().CreateCommand();
            command.CommandText = migration.Pragma;
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains(migration.Column))
            {
                await Database.ExecuteSqlRawAsync(migration.Alter);
            }
        }
        finally { await Database.CloseConnectionAsync(); }
    }

    private enum ScreenReaderSchemaColumn
    {
        RunEnabled,
        RunStatus,
        RunAverageScore,
        RunCancellationRequested,
        PageEnabled,
        PageScore
    }

}
