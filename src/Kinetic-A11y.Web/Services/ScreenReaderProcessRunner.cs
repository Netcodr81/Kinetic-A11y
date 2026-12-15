using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Kinetic;

/// <summary>Runs one isolated Node.js Playwright process with bounded output and process-tree cancellation.</summary>
public sealed class ScreenReaderProcessRunner(
    IWebHostEnvironment environment,
    IOptions<ScreenReaderOptions> options,
    IOptions<CrawlerOptions> crawlerOptions,
    ScreenReaderArtifactStore artifacts,
    ILogger<ScreenReaderProcessRunner> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ScreenReaderOptions _options = options.Value;
    private readonly string _contentRoot = environment.ContentRootPath;

    public async Task<ScreenReaderProcessOutcome> RunAsync(ScreenReaderJob job, Uri rootUrl, CancellationToken ct)
    {
        var jobDirectory = artifacts.PrepareJobDirectory(job.DiscoveryRunId, job.Id);
        var manifestPath = artifacts.GetManifestPath(job.DiscoveryRunId, job.Id);
        var resultPath = artifacts.GetResultPath(job.DiscoveryRunId, job.Id);
        var hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { rootUrl.Host };
        foreach (var host in crawlerOptions.Value.AllowedHosts.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            hosts.Add(host.Trim().ToLowerInvariant());
        }

        var manifest = new ScreenReaderWorkerManifest
        {
            SchemaVersion = 1,
            RunId = job.DiscoveryRunId,
            JobId = job.Id,
            RootUrl = rootUrl.AbsoluteUri,
            PageUrl = job.PageUrl,
            AllowedHosts = hosts.ToArray(),
            ArtifactDirectory = jobDirectory,
            ResultPath = resultPath,
            TimeoutMs = checked(_options.ProcessTimeoutSeconds * 1000),
            ExpectedVirtualScreenReaderVersion = _options.ExpectedVirtualScreenReaderVersion,
            ExpectedPlaywrightVersion = _options.ExpectedPlaywrightVersion
        };
        await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(manifest, JsonOptions), ct);

        var runnerPath = Path.GetFullPath(_options.RunnerPath, _contentRoot);
        var startInfo = new ProcessStartInfo
        {
            FileName = _options.NodePath,
            WorkingDirectory = _contentRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        if (!string.IsNullOrWhiteSpace(_options.BrowserPath))
        {
            startInfo.Environment["PLAYWRIGHT_BROWSERS_PATH"] =
                _options.BrowserPath == "0"
                    ? "0"
                    : Path.GetFullPath(_options.BrowserPath, _contentRoot);
        }

        startInfo.ArgumentList.Add(runnerPath);
        startInfo.ArgumentList.Add(manifestPath);

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        try
        {
            if (!process.Start())
            {
                return new ScreenReaderProcessOutcome(false, -1, "worker-start-failed", "Node.js process did not start.");
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            logger.LogWarning(ex, "Unable to start the screen-reader worker for job {JobId}", job.Id);
            return new ScreenReaderProcessOutcome(false, -1, "worker-start-failed", "Node.js worker could not start.");
        }

        var stdoutTask = ReadBoundedAsync(process.StandardOutput, 8192);
        var stderrTask = ReadBoundedAsync(process.StandardError, 8192);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.ProcessTimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException exception)
            {
                logger.LogDebug(exception, "Screen-reader worker process exited before it could be terminated.");
            }
            await process.WaitForExitAsync(CancellationToken.None);
            await Task.WhenAll(stdoutTask, stderrTask);
            if (ct.IsCancellationRequested)
            {
                throw;
            }

            return new ScreenReaderProcessOutcome(true, process.ExitCode, "worker-timeout",
                "Screen-reader worker exceeded its process timeout.");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode != 0)
        {
            logger.LogWarning("Screen-reader worker exited with code {ExitCode} for job {JobId}; output: {Output}",
                process.ExitCode, job.Id, string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);
            return new ScreenReaderProcessOutcome(false, process.ExitCode, "worker-process-failed",
                "Screen-reader worker exited before producing a valid result.");
        }

        return new ScreenReaderProcessOutcome(false, process.ExitCode, null, null);
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, int maxCharacters)
    {
        var result = new System.Text.StringBuilder(Math.Min(maxCharacters, 1024));
        var buffer = new char[512];
        int read;
        while ((read = await reader.ReadAsync(buffer)) > 0)
        {
            var remaining = maxCharacters - result.Length;
            if (remaining > 0)
            {
                result.Append(buffer, 0, Math.Min(read, remaining));
            }
        }

        return result.ToString();
    }
}

public sealed class ScreenReaderWorkerManifest
{
    public int SchemaVersion { get; set; }
    public Guid RunId { get; set; }
    public Guid JobId { get; set; }
    public required string RootUrl { get; set; }
    public required string PageUrl { get; set; }
    public required string[] AllowedHosts { get; set; }
    public required string ArtifactDirectory { get; set; }
    public required string ResultPath { get; set; }
    public int TimeoutMs { get; set; }
    public required string ExpectedVirtualScreenReaderVersion { get; set; }
    public required string ExpectedPlaywrightVersion { get; set; }
}

public sealed record ScreenReaderProcessOutcome(bool TimedOut, int ExitCode, string? ErrorCode, string? ErrorMessage);
