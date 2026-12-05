using System.Reflection;
using NuGet.Versioning;

namespace CPDLCServer.Infrastructure;

/// <summary>
/// The version of the server. The build sets it in the informational version of the assembly.
/// </summary>
public static class ServerVersion
{
    public static NuGetVersion Current { get; } = Read();

    static NuGetVersion Read()
    {
        var informationalVersion = typeof(ServerVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (informationalVersion is null || !NuGetVersion.TryParse(informationalVersion, out var version))
            throw new Exception($"The server version {informationalVersion} is not a valid version");

        return version;
    }
}
