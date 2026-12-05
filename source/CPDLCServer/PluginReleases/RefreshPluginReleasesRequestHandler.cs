using CPDLCServer.Infrastructure;
using CPDLCServer.Persistence;
using MediatR;

namespace CPDLCServer.PluginReleases;

public class RefreshPluginReleasesRequestHandler(
    IGitHubReleaseClient gitHubReleaseClient,
    IPluginReleaseRepository pluginReleaseRepository,
    PluginReleaseStatus status,
    IClock clock,
    IUnitOfWork unitOfWork,
    ILogger logger)
    : IRequestHandler<RefreshPluginReleasesRequest>
{
    public async Task Handle(RefreshPluginReleasesRequest request, CancellationToken cancellationToken)
    {
        GitHubPluginRelease[] gitHubReleases;
        try
        {
            gitHubReleases = await gitHubReleaseClient.GetPluginReleases(cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            status.SetError(clock.UtcNow(), ex.Message);
            throw;
        }

        var cachedReleases = (await pluginReleaseRepository.All(cancellationToken)).ToDictionary(r => r.Version);
        var activePlugin = await pluginReleaseRepository.LoadActiveInfo(cancellationToken);

        var gitHubVersions = new HashSet<string>();
        foreach (var gitHubRelease in gitHubReleases)
        {
            var version = gitHubRelease.Version.ToNormalizedString();
            gitHubVersions.Add(version);

            if (cachedReleases.TryGetValue(version, out var cachedRelease))
            {
                // The download count stays
                cachedRelease.TagName = gitHubRelease.TagName;
                cachedRelease.Name = gitHubRelease.Name;
                cachedRelease.Notes = gitHubRelease.Notes;
                cachedRelease.PublishedAt = gitHubRelease.PublishedAt;
                cachedRelease.IsPrerelease = gitHubRelease.IsPrerelease;
                cachedRelease.AssetUrl = gitHubRelease.AssetUrl;
                cachedRelease.AssetSize = gitHubRelease.AssetSize;
                continue;
            }

            await pluginReleaseRepository.Add(
                new PluginRelease
                {
                    Version = version,
                    TagName = gitHubRelease.TagName,
                    Name = gitHubRelease.Name,
                    Notes = gitHubRelease.Notes,
                    PublishedAt = gitHubRelease.PublishedAt,
                    IsPrerelease = gitHubRelease.IsPrerelease,
                    AssetUrl = gitHubRelease.AssetUrl,
                    AssetSize = gitHubRelease.AssetSize
                },
                cancellationToken);
        }

        // Remove the releases that were deleted on GitHub. Keep the active release, so that the home page can show its
        // release notes.
        var removedReleases = cachedReleases.Values
            .Where(r => !gitHubVersions.Contains(r.Version) && r.Version != activePlugin?.Version)
            .ToArray();

        foreach (var removedRelease in removedReleases)
            await pluginReleaseRepository.Remove(removedRelease, cancellationToken);

        var checkedAt = clock.UtcNow();
        unitOfWork.AfterCommit(_ =>
        {
            status.SetSuccess(checkedAt);
            logger.Information(
                "Plugin releases refreshed: {Count} releases on GitHub, {Removed} removed",
                gitHubReleases.Length,
                removedReleases.Length);
            return Task.CompletedTask;
        });
    }
}
