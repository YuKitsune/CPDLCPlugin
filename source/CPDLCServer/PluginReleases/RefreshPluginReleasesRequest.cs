using MediatR;

namespace CPDLCServer.PluginReleases;

// Updates the cached list of plugin releases from GitHub. Does not download a plugin zip.
public record RefreshPluginReleasesRequest : IRequest;
