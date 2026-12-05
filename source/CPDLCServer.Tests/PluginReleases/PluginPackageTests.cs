using System.IO.Compression;
using CPDLCServer.PluginReleases;
using NuGet.Versioning;

namespace CPDLCServer.Tests.PluginReleases;

public class PluginPackageTests
{
    [Fact]
    public void CheckVersion_AcceptsTheSameVersion()
    {
        // Arrange
        var package = CreateZip(("version.txt", "1.2.3"), ("CPDLCPlugin.dll", "dll"));

        // Act & Assert
        PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3"));
    }

    [Fact]
    public void CheckVersion_IgnoresWhitespaceAroundTheVersion()
    {
        // Arrange
        var package = CreateZip(("version.txt", " 1.2.3\r\n"));

        // Act & Assert
        PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3"));
    }

    [Fact]
    public void CheckVersion_RejectsADifferentVersion()
    {
        // Arrange
        var package = CreateZip(("version.txt", "1.2.4"));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3")));
    }

    [Fact]
    public void CheckVersion_RejectsAVersionFileWithoutAVersion()
    {
        // Arrange
        var package = CreateZip(("version.txt", "not a version"));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3")));
    }

    [Fact]
    public void CheckVersion_AcceptsAZipWithoutAVersionFile()
    {
        // Arrange: the zips of older releases have no version.txt
        var package = CreateZip(("CPDLCPlugin.dll", "dll"));

        // Act & Assert
        PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3"));
    }

    [Fact]
    public void CheckVersion_RejectsAFileThatIsNotAZip()
    {
        // Arrange
        var package = "not a zip"u8.ToArray();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => PluginPackage.CheckVersion(package, NuGetVersion.Parse("1.2.3")));
    }

    static byte[] CreateZip(params (string Name, string Content)[] files)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return stream.ToArray();
    }
}
