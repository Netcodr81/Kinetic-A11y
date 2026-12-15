using Kinetic;
using Kinetic_A11y.Web;
using Kinetic_A11y.Web.Components;
using Microsoft.AspNetCore.DataProtection;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddDataProtection().SetApplicationName("CIOBlazorPublicTemplate")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90))
    .PersistKeysToFileSystem(new DirectoryInfo(Environment.CurrentDirectory + "\\App_Keys\\"));

builder.Services.AddWebServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddDiscoveryServices(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

await app.Services.InitializeDiscoveryDatabaseAsync(app.Logger);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseSerilogRequestLogging();

app.UseAntiforgery();

app.MapGet("/runs/{runId:guid}/export", async (
    Guid runId,
    IDbContextFactory<DiscoveryDbContext> factory,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var rows = await db.DiscoveredPdfs.AsNoTracking().Where(x => x.DiscoveryRunId == runId)
        .OrderBy(x => x.FileName).ToListAsync(ct);
    static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    var lines = new List<string> { "FileName,Url,SourcePageUrl,ContentType,FileSizeBytes,Status,DiscoveryMethod" };
    lines.AddRange(rows.Select(x => string.Join(",", Csv(x.FileName), Csv(x.Url), Csv(x.SourcePageUrl),
        Csv(x.ContentType), x.FileSizeBytes?.ToString() ?? "", Csv(x.Status.ToString()), Csv(x.DiscoveryMethod))));
    return Results.File(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), "text/csv",
        $"discovered-pdfs-{runId}.csv");
});

app.MapGet("/runs/{runId:guid}/accessibility/export", async (
    Guid runId,
    IDbContextFactory<DiscoveryDbContext> factory,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var pages = await db.PageAccessibilityResults.AsNoTracking().Include(x => x.Violations)
        .Where(x => x.DiscoveryRunId == runId).ToListAsync(ct);
    static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    var quality = await db.PageQualityResults.AsNoTracking().Where(x => x.DiscoveryRunId == runId)
        .ToDictionaryAsync(x => x.Url, ct);
    var lines = new List<string>
    {
        "PageUrl,Score,ScoringMethod,Critical,Serious,Moderate,Minor,PageError,RuleId,WcagLevel,Impact,NodeCount,Help,HelpUrl,SampleTarget"
    };
    foreach (var page in pages.OrderBy(x => x.Score ?? -1).ThenBy(x => x.Url))
    {
        var prefix = string.Join(",", Csv(page.Url), page.Score?.ToString() ?? "",
            Csv(quality.ContainsKey(page.Url) ? "DubBot-style" : "Legacy weighted"), page.CriticalCount, page.SeriousCount,
            page.ModerateCount, page.MinorCount, Csv(page.Error));
        if (page.Violations.Count == 0)
        {
            lines.Add(prefix + ",,,,,,,");
            continue;
        }

        lines.AddRange(page.Violations
            .OrderByDescending(v => AccessibilityScoring.ImpactWeight(v.Impact)).ThenByDescending(v => v.NodeCount)
            .Select(v => string.Join(",", prefix, Csv(v.RuleId), Csv(v.WcagLevel), Csv(v.Impact), v.NodeCount,
                Csv(v.Help), Csv(v.HelpUrl), Csv(v.SampleTarget))));
    }

    return Results.File(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), "text/csv",
        $"accessibility-{runId}.csv");
});

app.MapGet("/runs/{runId:guid}/quality/export", async (
    Guid runId,
    IDbContextFactory<DiscoveryDbContext> factory,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var pages = await db.PageQualityResults.AsNoTracking().Where(x => x.DiscoveryRunId == runId).ToListAsync(ct);
    static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    static string Number(double? value) =>
        value?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) ?? "";
    var lines = new List<string>
    {
        "PageUrl,OverallScore,AccessibilityScore,BrokenLinksScore,SeoScore,BestPracticesScore,LinkCheckError,IssuesJson"
    };
    lines.AddRange(pages.OrderBy(x => x.Url).Select(x => string.Join(",", Csv(x.Url), Number(x.OverallScore),
        Number(x.AccessibilityScore), Number(x.BrokenLinksScore), Number(x.SeoScore), Number(x.BestPracticesScore),
        Csv(x.LinkCheckError), Csv(x.IssuesJson))));
    return Results.File(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), "text/csv",
        $"quality-{runId}.csv");
});

app.MapGet("/runs/{runId:guid}/screen-reader/export.json", async (
    Guid runId,
    IDbContextFactory<DiscoveryDbContext> factory,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var run = await db.DiscoveryRuns.AsNoTracking().SingleOrDefaultAsync(x => x.Id == runId, ct);
    if (run is null)
    {
        return Results.NotFound();
    }

    var jobs = await db.ScreenReaderJobs.AsNoTracking()
        .Where(x => x.DiscoveryRunId == runId)
        .Include(x => x.Result).ThenInclude(x => x!.Criteria)
        .Include(x => x.Result).ThenInclude(x => x!.Artifacts)
        .AsSplitQuery()
        .ToListAsync(ct);
    var rows = jobs.Select(job => new
    {
        job.Id,
        job.PageUrl,
        job.Kind,
        job.SuiteId,
        job.Status,
        job.AttemptCount,
        job.ErrorCode,
        Result = job.Result is null ? null : new
        {
            job.Result.Score,
            job.Result.DurationMilliseconds,
            job.Result.Engine,
            job.Result.EngineVersion,
            job.Result.BrowserVersion,
            job.Result.Transcript,
            job.Result.ErrorCode,
            job.Result.ErrorMessage,
            Criteria = job.Result.Criteria.Select(check => new
            {
                check.CriterionId,
                check.Level,
                check.Status,
                check.TestId,
                check.Expected,
                check.Actual,
                check.Message,
                check.Target
            }),
            Artifacts = job.Result.Artifacts.Select(artifact => new
            {
                artifact.Kind,
                Url = $"/runs/{runId}/screen-reader/artifacts/{artifact.Id}"
            })
        }
    });

    return Results.Json(new
    {
        run.Id,
        run.ScanScreenReader,
        run.ScreenReaderStatus,
        run.AverageScreenReaderScore,
        Results = rows
    });
});

app.MapGet("/runs/{runId:guid}/screen-reader/export.csv", async (
    Guid runId,
    IDbContextFactory<DiscoveryDbContext> factory,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    if (!await db.DiscoveryRuns.AsNoTracking().AnyAsync(x => x.Id == runId, ct))
    {
        return Results.NotFound();
    }

    var jobs = await db.ScreenReaderJobs.AsNoTracking()
        .Where(x => x.DiscoveryRunId == runId)
        .Include(x => x.Result).ThenInclude(x => x!.Criteria)
        .Include(x => x.Result).ThenInclude(x => x!.Artifacts)
        .AsSplitQuery()
        .ToListAsync(ct);
    static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    var lines = new List<string>
    {
        "PageUrl,JobKind,SuiteId,JobStatus,AttemptCount,Score,CriterionId,Level,CheckStatus,TestId,Expected,Actual,Message,Target,TranscriptSummary,ArtifactUrls"
    };
    foreach (var job in jobs.OrderBy(x => x.PageUrl, StringComparer.Ordinal))
    {
        var result = job.Result;
        var artifacts = result is null ? "" : string.Join(" ",
            result.Artifacts.Select(x => $"/runs/{runId}/screen-reader/artifacts/{x.Id}"));
        var transcript = result?.Transcript;
        var summary = transcript is null || transcript.Length <= 2000 ? transcript : transcript[..2000];
        if (result is null || result.Criteria.Count == 0)
        {
            lines.Add(string.Join(",", new[]
            {
                Csv(job.PageUrl), Csv(job.Kind.ToString()), Csv(job.SuiteId), Csv(job.Status.ToString()),
                job.AttemptCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                result?.Score?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ""
            }.Concat(Enumerable.Repeat("", 8)).Append(Csv(summary)).Append(Csv(artifacts))));
            continue;
        }

        lines.AddRange(result.Criteria.Select(check => string.Join(",", Csv(job.PageUrl), Csv(job.Kind.ToString()),
            Csv(job.SuiteId), Csv(job.Status.ToString()),
            job.AttemptCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            result.Score?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
            Csv(check.CriterionId), Csv(check.Level), Csv(check.Status.ToString()), Csv(check.TestId),
            Csv(check.Expected), Csv(check.Actual), Csv(check.Message), Csv(check.Target),
            Csv(summary), Csv(artifacts))));
    }

    return Results.File(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), "text/csv",
        $"screen-reader-{runId}.csv");
});

app.MapGet("/runs/{runId:guid}/screen-reader/artifacts/{artifactId:guid}", async (
    Guid runId,
    Guid artifactId,
    IDbContextFactory<DiscoveryDbContext> factory,
    ScreenReaderArtifactStore artifactStore,
    Microsoft.Extensions.Options.IOptions<ScreenReaderOptions> options,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var artifact = await db.ScreenReaderArtifacts.AsNoTracking()
        .Include(x => x.Result).ThenInclude(x => x!.Job)
        .SingleOrDefaultAsync(x => x.Id == artifactId &&
            x.Result != null && x.Result.DiscoveryRunId == runId, ct);
    if (artifact?.Result?.Job is null)
    {
        return Results.NotFound();
    }

    var contentType = artifact.Kind switch
    {
        "screenshot" => "image/png",
        "trace" => "application/zip",
        "video" => "video/webm",
        "transcript" => "text/plain; charset=utf-8",
        _ => null
    };
    if (contentType is null)
    {
        return Results.NotFound();
    }

    var path = artifactStore.GetArtifactPath(runId, artifact.Result.Job.Id, artifact.RelativePath);
    var info = new FileInfo(path);
    if (!info.Exists || info.Length <= 0 ||
        info.Length > options.Value.MaxArtifactBytes || info.Length != artifact.SizeBytes)
    {
        return Results.NotFound();
    }

    return Results.File(path, contentType, Path.GetFileName(artifact.RelativePath));
});

app.MapGet("/runs/{runId:guid}/accessibility/violations/{violationId:guid}/preview", async (
    Guid runId,
    Guid violationId,
    IDbContextFactory<DiscoveryDbContext> factory,
    IssuePreviewStore previews,
    CancellationToken ct) =>
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var violation = await db.AccessibilityViolations.AsNoTracking()
        .Include(x => x.PageAccessibilityResult)
        .SingleOrDefaultAsync(x => x.Id == violationId &&
                                  x.PageAccessibilityResult!.DiscoveryRunId == runId, ct);
    if (violation?.PreviewPath is null)
    {
        return Results.NotFound();
    }

    var path = previews.GetFullPath(runId, violationId);
    return File.Exists(path) ? Results.File(path, "image/png") : Results.NotFound();
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();
