using CPDLCServer.Persistence;
using MediatR;

namespace CPDLCServer.Auth.PluginTokens;

// Returns the number of deleted tokens. An ID that does not exist is ignored.
// The hub connections that use the deleted tokens are ended.
public class DeletePluginTokensCommandHandler(
    IPluginTokenRepository pluginTokenRepository,
    PluginConnections pluginConnections,
    IUnitOfWork unitOfWork,
    ILogger logger)
    : IRequestHandler<DeletePluginTokensCommand, int>
{
    public async Task<int> Handle(DeletePluginTokensCommand request, CancellationToken cancellationToken)
    {
        var pluginTokens = await pluginTokenRepository.FindByIds(request.Ids, cancellationToken);
        foreach (var pluginToken in pluginTokens)
            await pluginTokenRepository.Remove(pluginToken, cancellationToken);

        unitOfWork.AfterCommit(_ =>
        {
            foreach (var pluginToken in pluginTokens)
            {
                logger.Information(
                    "Plugin token of {Cid} deleted by {AdministratorCid}",
                    pluginToken.Cid, request.AdministratorCid);
            }

            var abortedCount = pluginConnections.Abort(pluginTokens.Select(t => t.Id).ToArray());
            if (abortedCount > 0)
                logger.Information("Ended {ConnectionCount} plugin connection(s) of the deleted tokens", abortedCount);

            return Task.CompletedTask;
        });

        return pluginTokens.Length;
    }
}
