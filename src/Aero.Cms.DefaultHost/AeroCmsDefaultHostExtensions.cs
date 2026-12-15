using Aero.Cms.Modules.Commerce.Client;
using Aero.Cms.Web.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Aero.Cms.DefaultHost;

/// <summary>
/// Maps the package-owned AeroCMS manager root and its client component assemblies.
/// </summary>
public static class AeroCmsDefaultHostExtensions
{
    /// <summary>Adds services owned by the default manager host profile.</summary>
    public static IServiceCollection AddAeroCmsDefaultHost(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAeroCommerceClient();
        return services;
    }

    /// <summary>Maps the complete default AeroCMS endpoint and manager component surface.</summary>
    public static WebApplication MapAeroCmsDefaultHost(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.MapAeroCms<AeroCmsRoot>(components => components
            .AddAdditionalAssemblies(typeof(Aero.Cms.Web.Client._Imports).Assembly)
            .AddAdditionalAssemblies(typeof(Aero.Cms.Modules.Commerce.Client._Imports).Assembly));
    }
}
