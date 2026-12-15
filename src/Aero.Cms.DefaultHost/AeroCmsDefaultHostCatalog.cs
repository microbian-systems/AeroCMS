using Aero.Cms.DefaultHost.Generated;
using Aero.Cms.Web.Bootstrap;

namespace Aero.Cms.DefaultHost;

/// <summary>
/// Connects the default source-generated module, Wolverine, and Orleans catalogs to AeroCMS.
/// </summary>
public static class AeroCmsDefaultHostCatalog
{
    /// <summary>Applies the complete default host profile to AeroCMS registration options.</summary>
    public static void Configure(AeroCmsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.ModuleDescriptors = GeneratedAeroModuleCatalog.Descriptors;
        options.ConfigureWolverine = GeneratedWolverineHandlerCatalog.Register;
        options.ConfigureGrains = GeneratedAeroGrainCatalog.Register;
    }
}
