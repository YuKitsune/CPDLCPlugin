namespace CPDLCServer.PluginReleases;

/// <summary>
/// The result of the latest check of the GitHub releases, for the administrator page.
/// The status is in memory, so it is empty after a restart until the first check.
/// </summary>
public class PluginReleaseStatus
{
    readonly Lock _lock = new();

    public DateTimeOffset? LastCheckedAt { get; private set; }

    // Null when the latest check was successful
    public string? LastError { get; private set; }

    public void SetSuccess(DateTimeOffset checkedAt)
    {
        lock (_lock)
        {
            LastCheckedAt = checkedAt;
            LastError = null;
        }
    }

    public void SetError(DateTimeOffset checkedAt, string error)
    {
        lock (_lock)
        {
            LastCheckedAt = checkedAt;
            LastError = error;
        }
    }
}
