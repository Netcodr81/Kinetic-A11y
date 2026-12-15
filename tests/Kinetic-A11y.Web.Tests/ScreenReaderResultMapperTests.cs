using Kinetic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Kinetic.Tests;

public sealed class ScreenReaderResultMapperTests
{
    [Theory]
    [InlineData("null", "[]", "[]")]
    [InlineData("\"Transcript\"", "null", "[]")]
    [InlineData("\"Transcript\"", "[]", "null")]
    [InlineData("\"Transcript\"", "[null]", "[]")]
    [InlineData("\"Transcript\"", "[]", "[null]")]
    [InlineData("\"Transcript\"", "[{\"criterionId\":\"9.9.9\",\"level\":\"A\",\"status\":\"passed\",\"testId\":\"unknown\"}]", "[]")]
    [InlineData("\"Transcript\"", "[{\"criterionId\":\"2.4.4\",\"level\":\"A\",\"status\":\"passed\",\"testId\":\"duplicate\"},{\"criterionId\":\"2.4.4\",\"level\":\"A\",\"status\":\"passed\",\"testId\":\"duplicate\"}]", "[]")]
    [InlineData("\"Transcript\"", "[]", "[{\"kind\":\"screenshot\",\"path\":\"../result.json\"}]")]
    public async Task MapAsync_WhenWorkerContractIsInvalid_RejectsWorkerResult(
        string transcript,
        string checks,
        string artifacts)
    {
        var root = Path.Combine(Path.GetTempPath(), $"kinetic-vsr-mapper-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var job = new ScreenReaderJob
            {
                DiscoveryRunId = Guid.NewGuid(),
                PageUrl = "https://example.test/"
            };
            var artifactStore = CreateArtifactStore(root);
            artifactStore.PrepareJobDirectory(job.DiscoveryRunId, job.Id);
            var resultPath = artifactStore.GetResultPath(job.DiscoveryRunId, job.Id);
            await File.WriteAllTextAsync(resultPath, $$"""
                {
                  "schemaVersion": 1,
                  "status": "passed",
                  "pageUrl": "{{job.PageUrl}}",
                  "engine": "Guidepup Virtual Screen Reader",
                  "engineVersion": "0.33.0",
                  "browserVersion": "1.64.1",
                  "durationMilliseconds": 1,
                  "transcript": {{transcript}},
                  "checks": {{checks}},
                  "artifacts": {{artifacts}}
                }
                """);
            var mapper = new ScreenReaderResultMapper(
                artifactStore,
                Options.Create(new ScreenReaderOptions()));

            await Assert.ThrowsAsync<InvalidDataException>(() => mapper.MapAsync(job, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task MapAsync_WhenContractIsValid_CalculatesScoreAndMapsCoverage()
    {
        var root = Path.Combine(Path.GetTempPath(), $"kinetic-vsr-mapper-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var job = new ScreenReaderJob
            {
                DiscoveryRunId = Guid.NewGuid(),
                PageUrl = "https://example.test/"
            };
            var artifactStore = CreateArtifactStore(root);
            artifactStore.PrepareJobDirectory(job.DiscoveryRunId, job.Id);
            await File.WriteAllTextAsync(artifactStore.GetResultPath(job.DiscoveryRunId, job.Id), $$"""
                {
                  "schemaVersion": 1,
                  "status": "failed",
                  "pageUrl": "{{job.PageUrl}}",
                  "engine": "Guidepup Virtual Screen Reader",
                  "engineVersion": "0.33.0",
                  "browserVersion": "1.64.1",
                  "durationMilliseconds": 1,
                  "transcript": "Page title",
                  "checks": [
                    {
                      "criterionId": "2.4.4",
                      "level": "A",
                      "status": "failed",
                      "testId": "generic.link-name",
                      "expected": "Named links",
                      "actual": "Unnamed link"
                    },
                    {
                      "criterionId": "1.3.1",
                      "level": "A",
                      "status": "manual-review",
                      "testId": "generic.structure"
                    }
                  ],
                  "artifacts": []
                }
                """);
            var mapper = new ScreenReaderResultMapper(
                artifactStore,
                Options.Create(new ScreenReaderOptions()));

            var mapped = await mapper.MapAsync(job, CancellationToken.None);

            Assert.Equal(95, mapped.Result.Score);
            Assert.Equal(ScreenReaderJobStatus.Failed, mapped.Result.Status);
            Assert.Equal(
                ScreenReaderCheckStatus.ManualReview,
                Assert.Single(mapped.Result.Criteria, x => x.CriterionId == "1.3.1").Status);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ScreenReaderArtifactStore CreateArtifactStore(string root) =>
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
