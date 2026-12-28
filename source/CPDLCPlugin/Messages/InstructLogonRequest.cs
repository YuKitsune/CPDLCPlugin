using MediatR;
using Serilog;
using VatSysExtensions.MediatR;

namespace CPDLCPlugin.Messages;

// Other plugins send this request to the mailbox of the plugin. See CpdlcMessages.InstructLogon.
public record InstructLogonRequest(string Callsign, string StationId) : IRequest<InstructLogonResponse>;

// The reply to InstructLogonRequest. Error is null if the plugin sent the instruction.
public record InstructLogonResponse(string? Error);

// The same as the connection request of the plugin (SendConnectionRequestRequest), for a station that another plugin
// gives.
[PluginMessageHandler(CpdlcMessages.InstructLogon)]
public class InstructLogonRequestHandler(Extension plugin, ILogger logger)
    : IRequestHandler<InstructLogonRequest, InstructLogonResponse>
{
    public async Task<InstructLogonResponse> Handle(InstructLogonRequest request, CancellationToken cancellationToken)
    {
        var stationId = request.StationId.Trim().ToUpperInvariant();
        if (stationId.Length == 0)
            return new InstructLogonResponse("Station required");

        if (plugin.ConnectionManager is not { IsConnected: true } connectionManager)
            return new InstructLogonResponse("Not connected to the CPDLC server");

        // The messenger does not send exceptions to the other plugin, thus the reply has the error
        try
        {
            logger.Information("Instructing {Callsign} to log on to {StationId}", request.Callsign, stationId);
            await connectionManager.RequestConnection(request.Callsign, stationId, cancellationToken);
            return new InstructLogonResponse(null);
        }
        catch (Exception ex)
        {
            logger.Error(ex, "Cannot instruct {Callsign} to log on to {StationId}", request.Callsign, stationId);
            return new InstructLogonResponse(ex.Message);
        }
    }
}
