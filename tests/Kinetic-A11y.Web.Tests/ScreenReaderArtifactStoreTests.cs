using Kinetic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Kinetic.Tests;

public sealed class ScreenReaderArtifactStoreTests
{
    [Fact]
    public void GetArtifactPath_WhenPathIsNotAllowlisted_RejectsIt()
    {
        var root = CreateRoot();
        try
        {
            var store = CreateStore(root);

            Assert.Throws<InvalidOperationException>(() =>
                store.GetArtifactPath(Guid.NewGuid(), Guid.NewGuid(), "../outside.txt"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ValidateRunSize_WhenArtifactsExceedLimit_RejectsRun()
    {
        var root = CreateRoot();
        try
        {
            var runId = Guid.NewGuid();
            var jobId = Guid.NewGuid();
            var store = CreateStore(root);
            store.PrepareJobDirectory(runId, jobId);
            await File.WriteAllBytesAsync(
                store.GetArtifactPath(runId, jobId, "screenshot.png"),
                new byte[11]);

            Assert.Throws<InvalidDataException>(() =>
                store.ValidateRunSize(runId, 10, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void DeleteRun_RemovesTheRunArtifactDirectory()
    {
        var root = CreateRoot();
        try
        {
            var runId = Guid.NewGuid();
            var store = CreateStore(root);
            var jobDirectory = store.PrepareJobDirectory(runId, Guid.NewGuid());
            File.WriteAllText(Path.Combine(jobDirectory, "screenshot.png"), "artifact");

            store.DeleteRun(runId);

            Assert.False(Directory.Exists(Path.Combine(root, "artifacts", runId.ToString("N"))));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), $"kinetic-vsr-artifacts-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static ScreenReaderArtifactStore CreateStore(string root) =>
        new(
            new TestEnvironment(root),
            Options.Create(new ScreenReaderOptions { ArtifactDirectory = "artifacts" }),
            NullLogger<ScreenReaderArtifactStore>.Instance);

    private sealed class TestEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Kinetic.Tests";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = root;
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
