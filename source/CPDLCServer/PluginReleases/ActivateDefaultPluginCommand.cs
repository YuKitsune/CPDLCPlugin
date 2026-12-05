using MediatR;

namespace CPDLCServer.PluginReleases;

// When no plugin is active, activates the newest stable cached release in the version range.
// When a plugin is active, does nothing. A new version becomes active only when an administrator selects it.
public record ActivateDefaultPluginCommand : IRequest;
