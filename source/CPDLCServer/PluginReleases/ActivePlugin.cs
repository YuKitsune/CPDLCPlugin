namespace CPDLCServer.PluginReleases;

/// <summary>
/// The plugin version that controllers download from the home page. There is one or zero active plugins.
/// </summary>
public class ActivePlugin
{
    public required string Version { get; set; }

    // The plugin zip
    public required byte[] Package { get; set; }

    public DateTimeOffset ActivatedAt { get; set; }

    // The administrator that selected the version. Null when the server selected it automatically.
    public string? ActivatedByCid { get; set; }
}

// The active plugin without the zip
public record ActivePluginInfo(string Version, DateTimeOffset ActivatedAt, string? ActivatedByCid);
