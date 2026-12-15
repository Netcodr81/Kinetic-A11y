using Microsoft.Extensions.Options;

namespace Kinetic;

/// <summary>Stores worker artifacts outside the public web root and validates every resolved path.</summary>
public sealed class ScreenReaderArtifactStore
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    private readonly string _root;
    private readonly ILogger<ScreenReaderArtifactStore> _logger;

    public ScreenReaderArtifactStore(
        IWebHostEnvironment environment,
        IOptions<ScreenReaderOptions> options,
        ILogger<ScreenReaderArtifactStore> logger)
    {
        _root = Path.GetFullPath(options.Value.ArtifactDirectory, environment.ContentRootPath);
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        var webRootPrefix = webRoot.EndsWith(Path.DirectorySeparatorChar)
            ? webRoot
            : webRoot + Path.DirectorySeparatorChar;
        if (_root.Equals(webRoot, PathComparison) || _root.StartsWith(webRootPrefix, PathComparison))
        {
            throw new InvalidOperationException("Screen-reader artifacts must be stored outside the web root.");
        }

        _logger = logger;
    }

    public string PrepareJobDirectory(Guid runId, Guid jobId)
    {
        var path = GetJobDirectory(runId, jobId);
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        Directory.CreateDirectory(path);
        return path;
    }

    public string GetManifestPath(Guid runId, Guid jobId) =>
        ResolveInside(GetJobDirectory(runId, jobId), "manifest.json");

    public string GetResultPath(Guid runId, Guid jobId) =>
        ResolveInside(GetJobDirectory(runId, jobId), "result.json");

    public string GetArtifactPath(Guid runId, Guid jobId, string relativePath)
    {
        if (relativePath is not ("screenshot.png" or "trace.zip" or "video.webm" or "transcript.txt"))
        {
            throw new InvalidOperationException("The requested screen-reader artifact is not allowed.");
        }

        return ResolveInside(GetJobDirectory(runId, jobId), relativePath);
    }

    public void ValidateRunSize(Guid runId, long maxBytes, CancellationToken ct)
    {
        var directory = ResolveInside(_root, runId.ToString("N"));
        if (!Directory.Exists(directory))
        {
            return;
        }

        long total = 0;
        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var info = new FileInfo(file);
            if (info.Length > maxBytes || total > maxBytes - info.Length)
            {
                throw new InvalidDataException("Screen-reader artifacts exceed the configured size limit.");
            }

            total += info.Length;
        }
    }

    public void CleanWorkerFiles(Guid runId, Guid jobId)
    {
        foreach (var name in new[] { "manifest.json", "result.json", "result.json.tmp" })
        {
            var path = ResolveInside(GetJobDirectory(runId, jobId), name);
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Unable to remove temporary screen-reader worker file for job {JobId}", jobId);
            }
        }
    }

    public void DeleteRun(Guid runId)
    {
        var path = ResolveInside(_root, runId.ToString("N"));
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Unable to remove screen-reader artifacts for run {RunId}", runId);
        }
    }

    private string GetJobDirectory(Guid runId, Guid jobId) =>
        ResolveInside(ResolveInside(_root, runId.ToString("N")), jobId.ToString("N"));

    private static string ResolveInside(string directory, string child)
    {
        var fullDirectory = Path.GetFullPath(directory);
        var fullPath = Path.GetFullPath(Path.Combine(fullDirectory, child));
        var prefix = fullDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? fullDirectory
            : fullDirectory + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(prefix, PathComparison))
        {
            throw new InvalidOperationException("The screen-reader artifact path is outside its storage root.");
        }

        return fullPath;
    }
}
