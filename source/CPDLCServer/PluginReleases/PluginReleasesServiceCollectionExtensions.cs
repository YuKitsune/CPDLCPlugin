namespace CPDLCServer.PluginReleases;

public static class PluginReleasesServiceCollectionExtensions
{
    public static IServiceCollection AddPluginReleases(this IServiceCollection services)
    {
        services.AddScoped<IPluginReleaseRepository, PluginReleaseRepository>();
        services.AddSingleton<IGitHubReleaseClient, GitHubReleaseClient>();
        services.AddSingleton<PluginReleaseStatus>();
        services.AddHostedService<PluginReleaseCheckService>();

        return services;
    }
}
