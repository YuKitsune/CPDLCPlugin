using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.Git;
using Fallout.Common.IO;
using Fallout.Common.Tools.DotNet;
using Fallout.Common.Tools.GitHub;
using Fallout.Common.Tools.GitVersion;
using Fallout.Common.Tools.ILRepack;
using Octokit;
using Serilog;
using VatSysExtensions.Fallout;

namespace _build;

[SupportedOSPlatform("Windows")]
[GitHubActions(
    "build",
    GitHubActionsImage.WindowsLatest,
    OnPushBranches = ["main"],
    OnPullRequestBranches = ["main"],
    InvokedTargets = [nameof(CompilePlugin), nameof(Test)],
    FetchDepth = 0)]
[GitHubActions(
    "release",
    GitHubActionsImage.WindowsLatest,
    OnPushTags = ["v*"],
    InvokedTargets = [nameof(Release)],
    ImportSecrets = [nameof(GitHubToken)],
    EnableGitHubToken = true,
    FetchDepth = 0,
    WritePermissions = [GitHubActionsPermissions.Contents])]
class Build : FalloutBuild
{
    /// Support plugins are available for:
    ///   - JetBrains ReSharper        https://nuke.build/resharper
    ///   - JetBrains Rider            https://nuke.build/rider
    ///   - Microsoft VisualStudio     https://nuke.build/visualstudio
    ///   - Microsoft VSCode           https://nuke.build/vscode

    public static int Main () => Execute<Build>();

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    [Parameter("The name of the vatSys profile to install the extension to. If empty, the extension is installed for all the profiles (usually in Program Files).")]
    readonly string ProfileName;

    [Parameter("Path to vatSys.exe. If empty, the build downloads vatSys.")]
    readonly AbsolutePath VatSysExePath;

    [Parameter("GitHub token for creating releases")]
    [Secret]
    readonly string GitHubToken;

    [Parameter("Output directory for server build")]
    readonly string ServerOutputDirectory;

    [Parameter("Name of the migration to add")]
    readonly string MigrationName;

    [Parameter("Version to use instead of the GitVersion version, for example 1.0.0-rc1")]
    readonly string ForceVersion;

    [GitRepository]
    readonly GitRepository GitRepository;

    [GitVersion]
    readonly GitVersion GitVersion;

    const string ReleasePluginName = "CPDLCPlugin";
    const string DebugPluginName = "CPDLCPlugin - Debug";
    const string PluginAssemblyFileName = "CPDLCPlugin.dll";

    string PluginName => Configuration == Configuration.Debug ? DebugPluginName : ReleasePluginName;

    // Test projects
    AbsolutePath PluginTestsProjectPath => RootDirectory / "source" / "CPDLCPlugin.Tests" / "CPDLCPlugin.Tests.csproj";
    // AbsolutePath ContractTestsProjectPath => RootDirectory / "source" / "CPDLCServer.Tests" / "CPDLCServer.Tests.csproj";
    AbsolutePath ServerTestsProjectPath => RootDirectory / "source" / "CPDLCServer.Tests" / "CPDLCServer.Tests.csproj";

    // Plugin paths. The project builds as a vatSys extension, and as a normal vatSys plugin.
    AbsolutePath PluginProjectPath => RootDirectory / "source" / "CPDLCPlugin" / "CPDLCPlugin.csproj";
    AbsolutePath ExtensionBuildOutputDirectory => TemporaryDirectory / "build-extension";
    AbsolutePath PluginBuildOutputDirectory => TemporaryDirectory / "build-plugin";
    AbsolutePath ExtensionPackageDirectory => TemporaryDirectory / "package-extension";
    AbsolutePath PluginZipPath => TemporaryDirectory / $"CPDLCPlugin.{GetSemanticVersion()}.zip";
    AbsolutePath PluginPackageDirectory => TemporaryDirectory / "package-plugin";

    // Server paths
    AbsolutePath ServerProjectPath => RootDirectory / "source" / "CPDLCServer" / "CPDLCServer.csproj";
    AbsolutePath ServerBuildOutputDirectory => !string.IsNullOrEmpty(ServerOutputDirectory)
        ? (AbsolutePath)ServerOutputDirectory
        : TemporaryDirectory / "build-server";
    AbsolutePath ServerZipPath => TemporaryDirectory / $"CPDLCServer.{GetSemanticVersion()}.zip";
    AbsolutePath ServerPackageDirectory => TemporaryDirectory / "package-server";

    public Target CheckVersion => _ => _
        .Description("Prints the semantic version that will be assigned to the binaries.")
        .Unlisted()
        .Executes(() => Log.Information("Version: {Version}", GetSemanticVersion()));

    Target CompilePlugin => _ => _
        .Description("Compiles the extension and the plugin")
        .Executes(async () =>
        {
            var version = GetSemanticVersion();
            var vatSysExePath = await GetVatSysExePath();
            Log.Information(
                "Building version {Version} with configuration {Configuration}",
                version,
                Configuration);

            CompileExtensionBuild(vatSysExePath, version);
            CompilePluginBuild(vatSysExePath, version);
        });

    Target RepackPlugin => _ => _
        .Description("Combines all plugin dependencies into a single assembly using ILRepack. This helps avoid dependency conflicts with other vatSys plugins, and vatSys itself.")
        .DependsOn(CompilePlugin)
        .Executes(() =>
        {
            RepackAssembly(ExtensionBuildOutputDirectory);
            RepackAssembly(PluginBuildOutputDirectory);
        });

    // Target TestContracts => _ => _
    //     .Executes(() =>
    //     {
    //         Log.Information("Running Contract tests");
    //         DotNetTasks.DotNetTest(s => s
    //             .SetProjectFile(ContractTestsProjectPath)
    //             .SetConfiguration(Configuration));
    //     });

    Target TestPlugin => _ => _
        .Executes(async () =>
        {
            var vatSysExePath = await GetVatSysExePath();
            Log.Information("Running plugin tests");
            DotNetTasks.DotNetTest(s => s
                .SetProjectFile(PluginTestsProjectPath)
                .SetConfiguration(Configuration)
                .SetProperty("VatSysExePath", vatSysExePath));
        });

    Target TestServer => _ => _
        .Executes(() =>
        {
            Log.Information("Running server tests");
            DotNetTasks.DotNetTest(s => s
                .SetProjectFile(ServerTestsProjectPath)
                .SetConfiguration(Configuration));
        });

    Target Test => _ => _.DependsOn(TestPlugin, TestServer);

    Target Uninstall => _ => _
        .Description("Uninstalls the extension or the plugin.")
        .Executes(() =>
        {
            ExtensionBuildTasks.Uninstall(DebugPluginName, ProfileName);
            ExtensionBuildTasks.Uninstall(ReleasePluginName, ProfileName);

            var pluginsDirectory = ExtensionBuildTasks.GetPluginsDirectory(ProfileName);
            var configFilePath = pluginsDirectory / "Configs" / "CPDLCPlugin" / "CPDLC.yaml";
            if (configFilePath.FileExists())
            {
                configFilePath.DeleteFile();
                Log.Information("Config file {ConfigFile} deleted", configFilePath);
            }
        });

    Target InstallExtension => _ => _
        .Description("Installs the extension.")
        .DependsOn(RepackPlugin)
        .DependsOn(Uninstall)
        .Executes(() =>
        {
            var pluginsDirectory = ExtensionBuildTasks.GetPluginsDirectory(ProfileName);
            ExtensionBuildTasks.Install(ExtensionBuildOutputDirectory, PluginName, ProfileName);

            // Copy config
            var configFile = RootDirectory / "CPDLC.yaml";
            var configDestinationDirectory = pluginsDirectory / "Configs" / "CPDLC";
            configDestinationDirectory.CreateOrCleanDirectory();

            configFile.CopyToDirectory(configDestinationDirectory, ExistsPolicy.MergeAndOverwrite);
        });

    Target InstallPlugin => _ => _
        .Description("Installs the plugin.")
        .DependsOn(RepackPlugin)
        .DependsOn(Uninstall)
        .Executes(() =>
        {
            var pluginsDirectory = ExtensionBuildTasks.GetPluginsDirectory(ProfileName);
            var pluginDirectory = pluginsDirectory / PluginName;
            
            try
            {
                pluginDirectory.CreateOrCleanDirectory();
                foreach (var file in PluginBuildOutputDirectory.GetFiles())
                    file.CopyToDirectory(pluginDirectory, ExistsPolicy.MergeAndOverwrite);
            }
            catch (UnauthorizedAccessException ex)
            {
                // Usually, the plugins directory for all the profiles is in Program Files
                throw new UnauthorizedAccessException(
                    $"Cannot change {pluginDirectory}: {ex.Message} Run the build again as an administrator, or set " +
                    "--profile-name to install the plugin to a profile.",
                    ex);
            }

            Log.Information("Plugin installed to {PluginDirectory}", pluginDirectory);

            // Copy config
            var configFile = RootDirectory / "CPDLC.yaml";
            var configDestinationDirectory = pluginsDirectory / "Configs" / "CPDLC";
            configDestinationDirectory.CreateOrCleanDirectory();

            configFile.CopyToDirectory(configDestinationDirectory, ExistsPolicy.MergeAndOverwrite);
        });

    Target PackagePlugin => _ => _
        .Description("Bundles the extension into a .vsext package, and the plugin along with supplementary files into a zip archive.")
        .DependsOn(RepackPlugin)
        .DependsOn(
            // TestContracts,
            // TestCore,
            TestPlugin)
        .Executes(() =>
        {
            var dpiAwareFixScript = RootDirectory / "dpiawarefix.bat";
            var unblockDllsScript = RootDirectory / "unblock-dlls.bat";
            var configFile = RootDirectory / "CPDLC.yaml";

            // The extension
            ExtensionPackageDirectory.CreateOrCleanDirectory();
            ExtensionBuildTasks.Pack(ExtensionBuildOutputDirectory, ExtensionPackageDirectory, "CPDLCExtension", GetSemanticVersion());

            // The plugin
            PluginPackageDirectory.CreateOrCleanDirectory();

            // Copy plugin assemblies
            foreach (var absolutePath in PluginBuildOutputDirectory.GetFiles().Where(f => f.Extension != ".pdb"))
            {
                absolutePath.CopyToDirectory(PluginPackageDirectory, ExistsPolicy.MergeAndOverwrite);
            }

            configFile.CopyToDirectory(PluginPackageDirectory, ExistsPolicy.FileOverwrite);
            dpiAwareFixScript.CopyToDirectory(PluginPackageDirectory, ExistsPolicy.FileOverwrite);
            unblockDllsScript.CopyToDirectory(PluginPackageDirectory, ExistsPolicy.FileOverwrite);

            if (PluginZipPath.FileExists())
                PluginZipPath.DeleteFile();

            Log.Information("Packaging {OutputDirectory} to {ZipPath}", PluginPackageDirectory, PluginZipPath);
            PluginPackageDirectory.ZipTo(PluginZipPath);
        });

    Target CompileServer => _ => _
        .Description("Compiles the server")
        .DependsOn(
            TestServer
            // TestContracts
        )
        .Executes(() =>
        {
            var version = GetSemanticVersion();
            Log.Information(
                "Publishing CPDLCServer version {Version} with configuration {Configuration}",
                version,
                Configuration);

            DotNetTasks.DotNetPublish(s => s
                .SetProject(ServerProjectPath)
                .SetConfiguration(Configuration)
                .SetOutput(ServerBuildOutputDirectory)
                .SetVersion(version)
                .SetAssemblyVersion(GetMajorMinorPatch())
                .SetFileVersion(GetMajorMinorPatch())
                .SetInformationalVersion(version));

            Log.Information("Server published to {OutputDirectory}", ServerBuildOutputDirectory);
        });

    Target AddMigration => _ => _
        .Description("Adds an EF Core migration for each database provider of the server (SQLite and PostgreSQL).")
        .Requires(() => MigrationName)
        .Executes(() =>
        {
            AddServerMigration("SqliteCpdlcDbContext", "Persistence/Migrations/Sqlite");
            AddServerMigration("PostgreSqlCpdlcDbContext", "Persistence/Migrations/PostgreSql");

            void AddServerMigration(string context, string outputDirectory)
            {
                Log.Information("Adding migration {MigrationName} for {Context}", MigrationName, context);
                DotNetTasks.DotNet(
                    $"ef migrations add {MigrationName} --project {ServerProjectPath} --context {context} --output-dir {outputDirectory}");
            }
        });

    Target PackageServer => _ => _
        .Description("Bundles the server into a zip archive.")
        .DependsOn(CompileServer)
        .Executes(() =>
        {
            ServerPackageDirectory.CreateOrCleanDirectory();

            // Copy all published server files
            foreach (var absolutePath in ServerBuildOutputDirectory.GetFiles().Where(f => f.Extension != ".pdb"))
            {
                absolutePath.CopyToDirectory(ServerPackageDirectory, ExistsPolicy.MergeAndOverwrite);
            }

            if (ServerZipPath.FileExists())
                ServerZipPath.DeleteFile();

            Log.Information("Packaging {OutputDirectory} to {ZipPath}", ServerPackageDirectory, ServerZipPath);
            ServerPackageDirectory.ZipTo(ServerZipPath);
        });

    Target Release => _ => _
        .Description("Creates a GitHub release with the extension, plugin, and server binaries, and the sample configuration attached.")
        .DependsOn(PackagePlugin, PackageServer)
        .Requires(() => GitHubToken)
        .Requires(() => GitRepository)
        .Requires(() => Configuration == Configuration.Release)
        .Executes(async () =>
        {
            var version = GetSemanticVersion();
            var tagName = $"v{version}";

            Log.Information("Creating GitHub release {TagName}", tagName);

            var credentials = new Credentials(GitHubToken);
            var githubClient = new GitHubClient(new ProductHeaderValue("nuke-build"))
            {
                Credentials = credentials
            };

            var repositoryOwner = GitRepository.GetGitHubOwner();
            var repositoryName = GitRepository.GetGitHubName();

            var newRelease = new NewRelease(tagName)
            {
                Name = version,
                Draft = false,
                Prerelease = false,
                GenerateReleaseNotes = true
            };

            var release = await githubClient.Repository.Release.Create(repositoryOwner, repositoryName, newRelease);
            Log.Information("Release created: {ReleaseUrl}", release.HtmlUrl);

            // Upload the extension package as an asset. The .vsext package is a zip file too.
            foreach (var extensionPackagePath in ExtensionPackageDirectory.GetFiles())
            {
                using var extensionPackageStream = File.OpenRead(extensionPackagePath);
                var extensionAssetUpload = new ReleaseAssetUpload
                {
                    FileName = extensionPackagePath.Name,
                    ContentType = "application/zip",
                    RawData = extensionPackageStream
                };

                var extensionAsset = await githubClient.Repository.Release.UploadAsset(release, extensionAssetUpload);
                Log.Information("Extension asset uploaded: {AssetUrl}", extensionAsset.BrowserDownloadUrl);
            }

            // Upload the plugin zip as an asset
            using var pluginZipStream = File.OpenRead(PluginZipPath);
            var pluginAssetUpload = new ReleaseAssetUpload
            {
                FileName = PluginZipPath.Name,
                ContentType = "application/zip",
                RawData = pluginZipStream
            };

            var pluginAsset = await githubClient.Repository.Release.UploadAsset(release, pluginAssetUpload);
            Log.Information("Plugin asset uploaded: {AssetUrl}", pluginAsset.BrowserDownloadUrl);

            // Upload the sample configuration as a separate asset. The extension package does not contain it, because
            // the configuration must be in the vatSys profile. The plugin zip contains a copy.
            var configFile = RootDirectory / "CPDLC.yaml";
            using var configStream = File.OpenRead(configFile);
            var configAssetUpload = new ReleaseAssetUpload
            {
                FileName = configFile.Name,
                ContentType = "application/yaml",
                RawData = configStream
            };

            var configAsset = await githubClient.Repository.Release.UploadAsset(release, configAssetUpload);
            Log.Information("Configuration asset uploaded: {AssetUrl}", configAsset.BrowserDownloadUrl);

            // Upload the server zip as an asset
            using var serverZipStream = File.OpenRead(ServerZipPath);
            var serverAssetUpload = new ReleaseAssetUpload
            {
                FileName = ServerZipPath.Name,
                ContentType = "application/zip",
                RawData = serverZipStream
            };

            var serverAsset = await githubClient.Repository.Release.UploadAsset(release, serverAssetUpload);
            Log.Information("Server asset uploaded: {AssetUrl}", serverAsset.BrowserDownloadUrl);
        });

    /// <summary>
    /// Publishes Docker image to GitHub Container Registry.
    /// TODO: Implement when ready to publish Docker images alongside releases.
    /// </summary>
    Target PublishDockerImage => _ => _
        .Description("Builds and uploads the Docker image for the server.")
        .Unlisted()
        .DependsOn(CompileServer)
        .Requires(() => Configuration == Configuration.Release)
        .Executes(() =>
        {
            // Future: docker build, docker tag, docker push to ghcr.io
            Log.Fatal("Docker image publishing not yet implemented");
        });

    // Do not set the assembly version in these builds. The SDK makes it from the version. If the build or the project
    // sets it, the XAML compiler adds it to the pack URIs of the views, and WPF can read the XAML of another build that
    // has the same assembly version (for example, two debug builds).

    // Builds the vatSys extension
    void CompileExtensionBuild(AbsolutePath vatSysExePath, string version)
    {
        DotNetTasks.DotNetBuild(s => s
            .SetProjectFile(PluginProjectPath)
            .SetConfiguration(Configuration)
            .SetOutputDirectory(ExtensionBuildOutputDirectory)
            .SetVersion(version)
            .SetFileVersion(GetMajorMinorPatch())
            .SetInformationalVersion(version)
            .SetProperty("VatSysExePath", vatSysExePath));
    }

    // Builds the normal vatSys plugin. The PLUGIN symbol adds the Plugin class.
    void CompilePluginBuild(AbsolutePath vatSysExePath, string version)
    {
        DotNetTasks.DotNetBuild(s => s
            .SetProjectFile(PluginProjectPath)
            .SetConfiguration(Configuration)
            .SetOutputDirectory(PluginBuildOutputDirectory)
            .SetVersion(version)
            .SetFileVersion(GetMajorMinorPatch())
            .SetInformationalVersion(version)
            .SetProperty("VatSysExePath", vatSysExePath)
            .SetProperty("BuildAsPlugin", true)
            // The plugin build has its own obj directory, so that the two builds do not use the files of each other
            .SetProperty("IntermediateOutputPath", @"obj\Plugin\"));

        // The VatSysExtensions.Hosting package copies extension.json to the output directory. The plugin build must not
        // contain it: in a vatSys plugins directory, the extension host would also load the plugin as an extension.
        (PluginBuildOutputDirectory / ExtensionBuildTasks.ManifestFileName).DeleteFile();
    }

    // Merges all the dependencies, except Harmony, into the plugin assembly, and deletes the merged files
    void RepackAssembly(AbsolutePath outputDirectory)
    {
        var mainAssembly = outputDirectory / PluginAssemblyFileName;
        AbsolutePath[] nonMergedAssemblies =
        [
            // ILRepack cannot merge Harmony, so it stays as a separate file next to the plugin
            outputDirectory / "0Harmony.dll"
        ];

        var assembliesToMerge = outputDirectory
            .GlobFiles("*.dll")
            .Except([mainAssembly, ..nonMergedAssemblies])
            .ToArray();

        if (!mainAssembly.FileExists())
            throw new Exception($"Main assembly not found: {mainAssembly}");

        if (assembliesToMerge.Length == 0)
        {
            Log.Information("No assemblies found to repack, skipping");
            return;
        }

        // Do not internalize: the extension host finds the VatSysExtensions.Hosting types by their public full names
        var settings = new ILRepackSettings()
            .SetAssemblies([mainAssembly.ToString(), ..assembliesToMerge.Select(a => a.ToString())])
            .SetInternalize(false)
            .SetParallel(true)
            .SetOutput(mainAssembly.ToString())
            .SetLib(outputDirectory.ToString());  // Tell ILRepack where to find referenced assemblies

        Log.Information("Repacking {Count} assemblies into {MainAssembly}", assembliesToMerge.Length, mainAssembly);
        foreach (var assembly in assembliesToMerge)
            Log.Information("  - {Assembly}", assembly.Name);

        ILRepackTasks.ILRepack(settings);

        // Clean up original merged DLLs
        foreach (var assembly in assembliesToMerge)
            assembly.DeleteFile();
    }

    // The parameter, or the vatSys that is installed, or a vatSys that the build downloaded before or downloads now. So
    // you do not need vatSys to build the plugin (for example, in GitHub Actions).
    async Task<AbsolutePath> GetVatSysExePath() =>
        VatSysExePath ?? await VatSysBuildTasks.FindOrDownloadVatSys();

    // The assembly and file versions cannot have a pre-release label or build metadata
    string GetMajorMinorPatch()
    {
        if (!string.IsNullOrEmpty(ForceVersion))
            return ForceVersion.Split('-', '+')[0];

        return GitVersion?.MajorMinorPatch ?? "0.0.0";
    }

    string GetSemanticVersion()
    {
        if (!string.IsNullOrEmpty(ForceVersion))
            return ForceVersion;

        // For main/master branch, or if we're on a detached head (building from a tag)
        // use major.minor.patch (e.g., "1.2.3")
        if (string.IsNullOrEmpty(GitVersion.BranchName) || GitVersion.BranchName is "main" or "master")
        {
            return GitVersion.MajorMinorPatch;
        }

        // For other branches (develop, hotfix, etc.): use SemVer format
        return GitVersion.SemVer;
    }
}
