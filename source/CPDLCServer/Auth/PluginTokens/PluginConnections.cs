using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace CPDLCServer.Auth.PluginTokens;

/// <summary>
/// The hub connections of each plugin token.
/// The token is checked only when the plugin connects, so a connection stays open after its token is deleted.
/// This list lets the server end the connections of a deleted token. The plugin must then authenticate again.
/// </summary>
public class PluginConnections
{
    readonly ConcurrentDictionary<string, PluginConnection> _connections = new();

    public void Add(Guid tokenId, HubCallerContext context)
    {
        _connections[context.ConnectionId] = new PluginConnection(tokenId, context);
    }

    public void Remove(string connectionId)
    {
        _connections.TryRemove(connectionId, out _);
    }

    // Ends the connections that use the tokens. Returns the number of connections that were ended.
    public int Abort(IReadOnlyCollection<Guid> tokenIds)
    {
        var connections = _connections.Values
            .Where(c => tokenIds.Contains(c.TokenId))
            .ToArray();

        foreach (var connection in connections)
        {
            connection.Context.Abort();
        }

        return connections.Length;
    }

    record PluginConnection(Guid TokenId, HubCallerContext Context);
}
