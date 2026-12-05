namespace CPDLCServer.PluginReleases;

/// <summary>
/// A plugin release from GitHub. The server keeps the list of releases, but downloads the plugin zip of a release only
/// when the release becomes active (see ActivatePluginCommand).
/// </summary>
public class PluginRelease
{
    public const int MaxVersionLength = 64;
    public const int MaxTagNameLength = 128;
    public const int MaxNameLength = 256;
    public const int MaxAssetUrlLength = 2048;

    // The normalised version, for example 1.2.3 or 1.2.3-rc.1
    public required string Version { get; init; }

    public required string TagName { get; set; }

    public required string Name { get; set; }

    // The release notes, in markdown
    public string? Notes { get; set; }

    public DateTimeOffset PublishedAt { get; set; }

    public bool IsPrerelease { get; set; }

    // The URL of the plugin zip on GitHub
    public required string AssetUrl { get; set; }

    public long AssetSize { get; set; }

    // The number of downloads of this version from this server
    public int DownloadCount { get; set; }
}
