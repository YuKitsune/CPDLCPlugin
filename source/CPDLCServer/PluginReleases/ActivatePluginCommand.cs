using MediatR;

namespace CPDLCServer.PluginReleases;

// Downloads the plugin zip of a cached release from GitHub, and makes it the active plugin.
// ActivatedByCid is the administrator that selected the version, or null when the server selected it automatically.
public record ActivatePluginCommand(string Version, string? ActivatedByCid) : IRequest;
