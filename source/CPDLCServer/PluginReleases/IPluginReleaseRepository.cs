namespace CPDLCServer.PluginReleases;

public interface IPluginReleaseRepository
{
    Task Add(PluginRelease release, CancellationToken cancellationToken);
    Task Remove(PluginRelease release, CancellationToken cancellationToken);
    Task<PluginRelease?> Find(string version, CancellationToken cancellationToken);
    Task<PluginRelease[]> All(CancellationToken cancellationToken);

    /// <summary>
    /// Adds 1 to the download count of the release immediately, without the unit of work.
    /// </summary>
    Task IncrementDownloadCount(string version, CancellationToken cancellationToken);

    Task SetActive(ActivePlugin activePlugin, CancellationToken cancellationToken);

    // Does not load the zip
    Task<ActivePluginInfo?> LoadActiveInfo(CancellationToken cancellationToken);

    Task<(string Version, byte[] Package)?> LoadActivePackage(CancellationToken cancellationToken);
}
