using System.ComponentModel.DataAnnotations;
using NuGet.Versioning;

namespace CPDLCServer.PluginReleases;

/// <summary>
/// The range of plugin versions that the server can offer to controllers, as a NuGet version range.
/// </summary>
public static class PluginVersionRangeFormat
{
    public static bool IsValid(string range)
    {
        return VersionRange.TryParse(range, out _);
    }

    // The configured range, or the default range if no range is configured
    public static VersionRange GetEffective(string? configuredRange, NuGetVersion serverVersion)
    {
        if (!string.IsNullOrWhiteSpace(configuredRange))
            return VersionRange.Parse(configuredRange);

        return GetDefault(serverVersion);
    }

    // The versions with the same major version as the server. For 0.x versions, the minor version must also be the same,
    // because SemVer allows breaking changes in each 0.x minor version.
    // The maximum is the lowest pre-release of the next version (for example 2.0.0-0), so that the range does not
    // include the pre-releases of the next version.
    public static VersionRange GetDefault(NuGetVersion serverVersion)
    {
        if (serverVersion.Major == 0)
        {
            return new VersionRange(
                new NuGetVersion(0, serverVersion.Minor, 0),
                includeMinVersion: true,
                new NuGetVersion(0, serverVersion.Minor + 1, 0, "0"),
                includeMaxVersion: false);
        }

        return new VersionRange(
            new NuGetVersion(serverVersion.Major, 0, 0),
            includeMinVersion: true,
            new NuGetVersion(serverVersion.Major + 1, 0, 0, "0"),
            includeMaxVersion: false);
    }
}

public class PluginVersionRangeAttribute : ValidationAttribute
{
    public PluginVersionRangeAttribute()
        : base("Enter a NuGet version range, for example [1.2.0, 2.0.0)")
    {
    }

    // An empty value is valid. It means the default range.
    public override bool IsValid(object? value)
    {
        return value is not string range ||
               string.IsNullOrWhiteSpace(range) ||
               PluginVersionRangeFormat.IsValid(range.Trim());
    }
}
