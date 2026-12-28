using CPDLCPlugin.Server;
using CPDLCServer.Contracts;
using MediatR;
using Serilog;
using VatSysExtensions.MediatR;

namespace CPDLCPlugin.Messages;

// Other plugins send this request to the mailbox of the plugin. See CpdlcMessages.ChangeNextDataAuthority.
public record ChangeNextDataAuthorityRequest(string Callsign, string? NextDataAuthority)
    : IRequest<ChangeNextDataAuthorityResponse>;

// The reply to ChangeNextDataAuthorityRequest. Error is null if the plugin changed the next data authority.
public record ChangeNextDataAuthorityResponse(string? NextDataAuthority, string? Error);

// A next data authority that another plugin sets stays until another plugin clears it: UpdateNextDataAuthorityRequest
// does not calculate it again. When it is cleared, the plugin calculates it again at the next flight plan update.
[PluginMessageHandler(CpdlcMessages.ChangeNextDataAuthority)]
public class ChangeNextDataAuthorityRequestHandler(
    IServerConnection serverConnection,
    AircraftConnectionStore aircraftConnectionStore,
    ILogger logger)
    : IRequestHandler<ChangeNextDataAuthorityRequest, ChangeNextDataAuthorityResponse>
{
    public async Task<ChangeNextDataAuthorityResponse> Handle(
        ChangeNextDataAuthorityRequest request,
        CancellationToken cancellationToken)
    {
        // The messenger does not send exceptions to the other plugin, thus the reply has the error
        try
        {
            return await Change(request, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.Error(ex, "Cannot change the next data authority of {Callsign}", request.Callsign);
            return new ChangeNextDataAuthorityResponse(null, ex.Message);
        }
    }

    async Task<ChangeNextDataAuthorityResponse> Change(
        ChangeNextDataAuthorityRequest request,
        CancellationToken cancellationToken)
    {
        if (!serverConnection.IsConnected)
            return new ChangeNextDataAuthorityResponse(null, "Not connected to the CPDLC server");

        var aircraftConnections = await aircraftConnectionStore.All(cancellationToken);
        var ourAircraft = aircraftConnections.FirstOrDefault(
            c => string.Equals(c.Callsign, request.Callsign, StringComparison.OrdinalIgnoreCase) &&
                 c.StationId == serverConnection.StationIdentifier &&
                 c.DataAuthorityState == DataAuthorityState.CurrentDataAuthority);

        if (ourAircraft is null)
            return new ChangeNextDataAuthorityResponse(null, $"Not the current data authority of {request.Callsign}");

        var nextDataAuthority = request.NextDataAuthority?.Trim().ToUpperInvariant();
        var exitTime = ourAircraft.NextDataAuthorityInfo switch
        {
            ValidNextDataAuthorityInfo valid => valid.ExitTime,
            ManualNextDataAuthorityInfo manual => manual.ExitTime,
            _ => (DateTimeOffset?)null
        };

        using var serverCallCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        serverCallCts.CancelAfter(TimeSpan.FromSeconds(10));

        if (string.IsNullOrEmpty(nextDataAuthority))
        {
            logger.Information("Next data authority for {Callsign} cleared by another plugin", ourAircraft.Callsign);
            ourAircraft.SetNextDataAuthorityInfo(NoneNextDataAuthorityInfo.Instance);
            await serverConnection.UpdateNextDataAuthority(ourAircraft.Callsign, null, null, serverCallCts.Token);
            return new ChangeNextDataAuthorityResponse(null, null);
        }

        logger.Information(
            "Next data authority for {Callsign} changed by another plugin: {NextDataAuthority}",
            ourAircraft.Callsign,
            nextDataAuthority);

        ourAircraft.SetNextDataAuthorityInfo(new ManualNextDataAuthorityInfo(nextDataAuthority!, exitTime));
        await serverConnection.UpdateNextDataAuthority(
            ourAircraft.Callsign,
            nextDataAuthority,
            exitTime,
            serverCallCts.Token);

        return new ChangeNextDataAuthorityResponse(nextDataAuthority, null);
    }
}
