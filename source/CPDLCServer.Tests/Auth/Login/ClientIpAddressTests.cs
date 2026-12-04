using System.Net;
using CPDLCServer.Auth.Login;
using Microsoft.AspNetCore.Http;

namespace CPDLCServer.Tests.Auth.Login;

public class ClientIpAddressTests
{
    [Fact]
    public void Get_WithoutTrustedHeader_IgnoresTheHeaders()
    {
        var clientIpAddress = new ClientIpAddress(null);
        var httpContext = CreateHttpContext();
        httpContext.Request.Headers["do-connecting-ip"] = "203.0.113.10";
        httpContext.Request.Headers["x-forwarded-for"] = "203.0.113.11";

        Assert.Equal("10.0.0.1", clientIpAddress.Get(httpContext));
    }

    [Fact]
    public void Get_WithTrustedHeader_ReturnsTheHeaderAddress()
    {
        var clientIpAddress = new ClientIpAddress("do-connecting-ip");
        var httpContext = CreateHttpContext();
        httpContext.Request.Headers["do-connecting-ip"] = "203.0.113.10";
        httpContext.Request.Headers["x-forwarded-for"] = "10.0.0.2";

        Assert.Equal("203.0.113.10", clientIpAddress.Get(httpContext));
    }

    [Fact]
    public void Get_WithForwardedForList_ReturnsTheLastAddress()
    {
        var clientIpAddress = new ClientIpAddress("x-forwarded-for");
        var httpContext = CreateHttpContext();
        httpContext.Request.Headers["x-forwarded-for"] = "198.51.100.1, 203.0.113.10";

        Assert.Equal("203.0.113.10", clientIpAddress.Get(httpContext));
    }

    [Fact]
    public void Get_WithoutTheTrustedHeaderInTheRequest_ReturnsTheConnectionAddress()
    {
        var clientIpAddress = new ClientIpAddress("do-connecting-ip");
        var httpContext = CreateHttpContext();

        Assert.Equal("10.0.0.1", clientIpAddress.Get(httpContext));
    }

    [Fact]
    public void Get_WithInvalidHeaderValue_ReturnsTheConnectionAddress()
    {
        var clientIpAddress = new ClientIpAddress("x-real-ip");
        var httpContext = CreateHttpContext();
        httpContext.Request.Headers["x-real-ip"] = "not an address";

        Assert.Equal("10.0.0.1", clientIpAddress.Get(httpContext));
    }

    static DefaultHttpContext CreateHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
        return httpContext;
    }
}
