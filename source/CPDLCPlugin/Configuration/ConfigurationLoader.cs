using System.IO;
using VatSysExtensions.Core.Configuration;
using YamlDotNet.Serialization;

namespace CPDLCPlugin.Configuration;

public static class ConfigurationLoader
{
    const string ConfigFileName = "CPDLC.yaml";

    // The extension host loads the assembly from bytes, thus Assembly.Location is empty. Give the directory of the
    // assembly file.
    public static PluginConfiguration Load(string pluginDirectory)
    {
        var configFilePath = ConfigurationLocator.LocateConfigurationFile(
            pluginDirectory,
            ConfigFileName,
            "CPDLC Plugin",
            "CPDLCPlugin",
            "CPDLC");

        // The keys in the file are the same as the property names, for example "ServerEndpoint"
        var configurationYaml = File.ReadAllText(configFilePath);
        var deserializer = new DeserializerBuilder().Build();
        var configuration = deserializer.Deserialize<PluginConfiguration>(configurationYaml);

        return configuration;
    }
}
