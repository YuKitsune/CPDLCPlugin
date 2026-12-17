using CPDLC.Messages;
using MediatR;
using Serilog;

namespace CPDLCPlugin.Messages;

public record ReplyToDownlinkRequest(
    string Recipient,
    Guid DialogueId,
    int DownlinkMessageId,
    UplinkMessageElement[] Elements,
    bool CanAction)
    : IRequest;

public class ReplyToDownlinkRequestHandler(Extension plugin, ILogger logger)
    : IRequestHandler<ReplyToDownlinkRequest>
{
    public async Task Handle(ReplyToDownlinkRequest request, CancellationToken cancellationToken)
    {
        logger.Information("Replying to downlink {DownlinkMessageId} in dialogue {DialogueId} for {Recipient}",
            request.DownlinkMessageId, request.DialogueId, request.Recipient);

        if (plugin.ConnectionManager is null || !plugin.ConnectionManager.IsConnected)
        {
            logger.Warning("Not connected to server");
            return;
        }

        await plugin.ConnectionManager.ReplyToDownlink(
            request.DialogueId,
            request.DownlinkMessageId,
            request.Elements,
            request.CanAction,
            cancellationToken);
    }
}
