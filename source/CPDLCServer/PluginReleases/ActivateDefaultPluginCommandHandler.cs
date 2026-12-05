using CPDLCServer.Infrastructure;
using CPDLCServer.Settings;
using MediatR;
using NuGet.Versioning;

namespace CPDLCServer.PluginReleases;

public class ActivateDefaultPluginCommandHandler(
    IPluginReleaseRepository pluginReleaseRepository,
    IServerSettingsProvider settingsProvider,
    IMediator mediator,
    ILogger logger)
    : IRequestHandler<ActivateDefaultPluginCommand>
{
    public async Task Handle(ActivateDefaultPluginCommand request, CancellationToken cancellationToken)
    {
        if (await pluginReleaseRepository.LoadActiveInfo(cancellationToken) is not null)
            return;

        var settings = await settingsProvider.Load(cancellationToken);
        var range = PluginVersionRangeFormat.GetEffective(settings.PluginVersionRange, ServerVersion.Current);

        var releases = await pluginReleaseRepository.All(cancellationToken);
        var newestStableVersion = releases
            .Where(r => !r.IsPrerelease)
            .Select(r => NuGetVersion.Parse(r.Version))
            .Where(v => !v.IsPrerelease && range.Satisfies(v))
            .Max();

        if (newestStableVersion is null)
        {
            logger.Warning("No plugin is active, and there is no stable plugin release in the version range {Range}", range);
            return;
        }

        await mediator.Send(new ActivatePluginCommand(newestStableVersion.ToNormalizedString(), ActivatedByCid: null), cancellationToken);
    }
}
