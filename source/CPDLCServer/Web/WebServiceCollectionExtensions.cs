using CPDLCServer.Auth;

namespace CPDLCServer.Web;

public static class WebServiceCollectionExtensions
{
    public static IServiceCollection AddWeb(this IServiceCollection services, AuthOptions authOptions)
    {
        services.AddSignalR().AddJsonProtocol();
        services.AddRazorPages(options =>
        {
            options.RootDirectory = "/Web/Pages";

            // All pages need a login. With VATSIM Connect, any VATSIM user can log in.
            // With the BuiltIn login, only the administrators log in.
            options.Conventions.AuthorizeFolder("/");
            options.Conventions.AllowAnonymousToPage("/Account/Login");
            options.Conventions.AllowAnonymousToPage("/Account/Logout");
            options.Conventions.AllowAnonymousToPage("/Setup/Index");
            options.Conventions.AllowAnonymousToPage("/Privacy");

            // With the BuiltIn login, controllers do not log in, so the plugin login needs no login
            if (authOptions.IsBuiltIn)
                options.Conventions.AllowAnonymousToPage("/Plugin/Authorize");

            // Only an administrator can open the Configuration area and change their password
            options.Conventions.AuthorizeFolder("/Configuration", AdministratorRequirement.PolicyName);
            options.Conventions.AuthorizePage("/Account/Password", AdministratorRequirement.PolicyName);
        });

        return services;
    }
}
