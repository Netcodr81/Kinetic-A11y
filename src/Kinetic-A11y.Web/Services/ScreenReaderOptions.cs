namespace Kinetic;

/// <summary>Configures the bounded Node.js virtual screen-reader worker.</summary>
public sealed class ScreenReaderOptions
{
    public bool Enabled { get; set; }
    public string NodePath { get; set; } = "node";
    public string RunnerPath { get; set; } = "screen-reader/runner.mjs";
    public string? BrowserPath { get; set; }
    public string ArtifactDirectory { get; set; } = "App_Data/screen-reader";
    public string ExpectedVirtualScreenReaderVersion { get; set; } = "0.33.0";
    public string ExpectedPlaywrightVersion { get; set; } = "1.64.1";
    public int MaxAttempts { get; set; } = 2;
    public int ProcessTimeoutSeconds { get; set; } = 300;
    public int LeaseSeconds { get; set; } = 360;
    public long MaxArtifactBytes { get; set; } = 20 * 1024 * 1024;
    public long MaxRunArtifactBytes { get; set; } = 100 * 1024 * 1024;
}
