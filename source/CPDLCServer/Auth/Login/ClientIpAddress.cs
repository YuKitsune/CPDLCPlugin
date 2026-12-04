using System.Net;

namespace CPDLCServer.Auth.Login;

/// <summary>
/// Gives the IP address of the client, for the login lockout and the rate limit.
/// Behind a proxy, the connection comes from the proxy, so the IP address of the client comes from a header that the
/// proxy adds. A client can also send this header, so the server reads it only when the ClientIpHeader setting names
/// it. Set ClientIpHeader only when all requests come through the proxy.
/// Without ClientIpHeader, the server uses the address of the connection.
/// </summary>
public class ClientIpAddress(string? trustedHeader)
{
    public const string ConfigurationKey = "ClientIpHeader";

    public string Get(HttpContext httpContext)
    {
        if (!string.IsNullOrWhiteSpace(trustedHeader) &&
            httpContext.Request.Headers.TryGetValue(trustedHeader, out var stringValues))
        {
            // A proxy adds the address that it received the request from at the end of the list.
            // The addresses before it can come from the client, so use the last address.
            var lastAddress = stringValues.ToString().Split(',')[^1].Trim();
            if (IPAddress.TryParse(lastAddress, out var address))
                return address.ToString();
        }

        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
