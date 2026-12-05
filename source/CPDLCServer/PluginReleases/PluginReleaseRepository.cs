using CPDLCServer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CPDLCServer.PluginReleases;

// The changes are saved when the unit of work is committed, except for the download count.
// Queries load the rows into the context, then read the local entities, so that the results include entities that are
// added in the unit of work and exclude entities that are removed in it.
public class PluginReleaseRepository(CpdlcDbContext dbContext) : IPluginReleaseRepository
{
    public Task Add(PluginRelease release, CancellationToken cancellationToken)
    {
        dbContext.PluginReleases.Add(release);
        return Task.CompletedTask;
    }

    public Task Remove(PluginRelease release, CancellationToken cancellationToken)
    {
        dbContext.PluginReleases.Remove(release);
        return Task.CompletedTask;
    }

    public async Task<PluginRelease?> Find(string version, CancellationToken cancellationToken)
    {
        return await dbContext.PluginReleases.FindAsync([version], cancellationToken);
    }

    public async Task<PluginRelease[]> All(CancellationToken cancellationToken)
    {
        await dbContext.PluginReleases.LoadAsync(cancellationToken);
        return dbContext.PluginReleases.Local.ToArray();
    }

    // Many controllers can download at the same time. A read and a write of the count in a unit of work would conflict,
    // so the database adds 1 in one statement.
    public async Task IncrementDownloadCount(string version, CancellationToken cancellationToken)
    {
        await dbContext.PluginReleases
            .Where(r => r.Version == version)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.DownloadCount, r => r.DownloadCount + 1), cancellationToken);
    }

    // Replaces the active plugin, or adds it if there is no active plugin
    public async Task SetActive(ActivePlugin activePlugin, CancellationToken cancellationToken)
    {
        var current = await dbContext.ActivePlugin.SingleOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            dbContext.ActivePlugin.Add(activePlugin);
            return;
        }

        current.Version = activePlugin.Version;
        current.Package = activePlugin.Package;
        current.ActivatedAt = activePlugin.ActivatedAt;
        current.ActivatedByCid = activePlugin.ActivatedByCid;
    }

    public async Task<ActivePluginInfo?> LoadActiveInfo(CancellationToken cancellationToken)
    {
        return await dbContext.ActivePlugin
            .AsNoTracking()
            .Select(p => new ActivePluginInfo(p.Version, p.ActivatedAt, p.ActivatedByCid))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<(string Version, byte[] Package)?> LoadActivePackage(CancellationToken cancellationToken)
    {
        var activePlugin = await dbContext.ActivePlugin
            .AsNoTracking()
            .Select(p => new { p.Version, p.Package })
            .SingleOrDefaultAsync(cancellationToken);

        if (activePlugin is null)
            return null;

        return (activePlugin.Version, activePlugin.Package);
    }
}
