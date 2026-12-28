using CPDLCPlugin.Server;
using CPDLCServer.Contracts;
using MediatR;
using VatSysExtensions.MediatR;

namespace CPDLCPlugin.Messages;

// Other plugins send this request to the mailbox of the plugin. See CpdlcMessages.GetNextDataAuthority.
public record GetNextDataAuthorityRequest(string Callsign) : IRequest<GetNextDataAuthorityResponse>;

// The reply to GetNextDataAuthorityRequest. NextDataAuthority is null if the aircraft has no next data authority.
public record GetNextDataAuthorityResponse(string? NextDataAuthority);

// The plugin calculates the next data authority only for the aircraft that it is the current data authority of. See
// UpdateNextDataAuthorityRequestHandler.
[PluginMessageHandler(CpdlcMessages.GetNextDataAuthority)]
public class GetNextDataAuthorityRequestHandler(
    IServerConnection serverConnection,
    AircraftConnectionStore aircraftConnectionStore)
    : IRequestHandler<GetNextDataAuthorityRequest, GetNextDataAuthorityResponse>
{
    static readonly GetNextDataAuthorityResponse None = new((string?)null);

    public async Task<GetNextDataAuthorityResponse> Handle(
        GetNextDataAuthorityRequest request,
        CancellationToken cancellationToken)
    {
        if (!serverConnection.IsConnected)
            return None;

        var aircraftConnections = await aircraftConnectionStore.All(cancellationToken);
        var ourAircraft = aircraftConnections.FirstOrDefault(
            c => string.Equals(c.Callsign, request.Callsign, StringComparison.OrdinalIgnoreCase) &&
                 c.StationId == serverConnection.StationIdentifier &&
                 c.DataAuthorityState == DataAuthorityState.CurrentDataAuthority);

        return ourAircraft?.NextDataAuthorityInfo switch
        {
            ValidNextDataAuthorityInfo info => new GetNextDataAuthorityResponse(info.NextDataAuthority),
            ManualNextDataAuthorityInfo info => new GetNextDataAuthorityResponse(info.NextDataAuthority),
            _ => None
        };
    }
}
