using CPDLCServer.Auth;

namespace CPDLCServer.Web;

public static class WebServiceCollectionExtensions
{
    public static IServiceCollection AddWeb(this IServiceCollection services)
    {
        services.AddSignalR().AddJsonProtocol();
        services.AddRazorPages(options =>
        {
            options.RootDirectory = "/Web/Pages";

            // Only an administrator can open the pages, with both login types
            options.Conventions.AuthorizeFolder("/", AdministratorRequirement.PolicyName);
            options.Conventions.AllowAnonymousToPage("/Account/Login");
            options.Conventions.AllowAnonymousToPage("/Account/Logout");
            options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
            options.Conventions.AllowAnonymousToPage("/Setup/Index");
            options.Conventions.AllowAnonymousToPage("/Privacy");

            // Controllers download the plugin from the home page
            options.Conventions.AllowAnonymousToPage("/Index");

            // Controllers are not administrators, so the plugin login page does its own check
            options.Conventions.AllowAnonymousToPage("/Plugin/Authorize");
        });

        return services;
    }
}
