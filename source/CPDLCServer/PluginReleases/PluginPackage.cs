using System.IO.Compression;
using NuGet.Versioning;

namespace CPDLCServer.PluginReleases;

/// <summary>
/// Checks a plugin zip. The build writes the version of the plugin to version.txt in the zip.
/// </summary>
public static class PluginPackage
{
    const string VersionFileName = "version.txt";

    // version.txt contains only a version, so a larger file is not a version file
    const int MaxVersionFileLength = 256;

    // Throws when the zip is not valid, or when its version.txt has a different version.
    // The zips of older releases have no version.txt. Then the version of the release is used.
    public static void CheckVersion(byte[] package, NuGetVersion expectedVersion)
    {
        ZipArchive archive;
        try
        {
            archive = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read);
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidOperationException("The plugin package is not a valid zip file", ex);
        }

        using (archive)
        {
            var versionFile = archive.GetEntry(VersionFileName);
            if (versionFile is null)
                return;

            if (versionFile.Length > MaxVersionFileLength)
                throw new InvalidOperationException($"The {VersionFileName} file in the plugin package is too large");

            using var reader = new StreamReader(versionFile.Open());
            var versionText = reader.ReadToEnd().Trim();

            if (!NuGetVersion.TryParse(versionText, out var version))
                throw new InvalidOperationException($"The {VersionFileName} file in the plugin package does not contain a valid version");

            if (version != expectedVersion)
                throw new InvalidOperationException($"The plugin package has version {version}, not {expectedVersion}");
        }
    }
}
