using CPDLCServer.Persistence;
using MediatR;

namespace CPDLCServer.Auth.PluginTokens;

// The hub connections that use the token are ended
public class RevokePluginTokenCommandHandler(
    IPluginTokenRepository pluginTokenRepository,
    PluginConnections pluginConnections,
    IUnitOfWork unitOfWork,
    ILogger logger)
    : IRequestHandler<RevokePluginTokenCommand>
{
    public async Task Handle(RevokePluginTokenCommand request, CancellationToken cancellationToken)
    {
        var pluginToken = await pluginTokenRepository.FindByHash(PluginTokenHash.Compute(request.Token), cancellationToken);
        if (pluginToken is null)
            return;

        await pluginTokenRepository.Remove(pluginToken, cancellationToken);

        unitOfWork.AfterCommit(_ =>
        {
            logger.Information("Plugin token revoked for {Cid}", pluginToken.Cid);
            pluginConnections.Abort([pluginToken.Id]);
            return Task.CompletedTask;
        });
    }
}
