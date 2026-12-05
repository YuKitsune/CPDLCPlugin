using CPDLCServer.Infrastructure;
using CPDLCServer.Persistence;
using CPDLCServer.Settings;
using MediatR;
using NuGet.Versioning;

namespace CPDLCServer.PluginReleases;

public class ActivatePluginCommandHandler(
    IPluginReleaseRepository pluginReleaseRepository,
    IGitHubReleaseClient gitHubReleaseClient,
    IServerSettingsProvider settingsProvider,
    IClock clock,
    IUnitOfWork unitOfWork,
    ILogger logger)
    : IRequestHandler<ActivatePluginCommand>
{
    public async Task Handle(ActivatePluginCommand request, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.Load(cancellationToken);
        if (!settings.PluginDownloadsEnabled)
            throw new InvalidOperationException("Plugin downloads are turned off");

        var release = await pluginReleaseRepository.Find(request.Version, cancellationToken)
            ?? throw new InvalidOperationException($"Plugin version {request.Version} is not in the list of releases");

        var version = NuGetVersion.Parse(release.Version);
        var range = PluginVersionRangeFormat.GetEffective(settings.PluginVersionRange, ServerVersion.Current);
        if (!range.Satisfies(version))
            throw new InvalidOperationException($"Plugin version {version} is not in the version range {range}");

        var package = await gitHubReleaseClient.DownloadAsset(release.AssetUrl, cancellationToken);
        PluginPackage.CheckVersion(package, version);

        await pluginReleaseRepository.SetActive(
            new ActivePlugin
            {
                Version = release.Version,
                Package = package,
                ActivatedAt = clock.UtcNow(),
                ActivatedByCid = request.ActivatedByCid
            },
            cancellationToken);

        unitOfWork.AfterCommit(_ =>
        {
            if (request.ActivatedByCid is null)
                logger.Information("Plugin version {Version} activated automatically", release.Version);
            else
                logger.Information("Plugin version {Version} activated by {Cid}", release.Version, request.ActivatedByCid);

            return Task.CompletedTask;
        });
    }
}
