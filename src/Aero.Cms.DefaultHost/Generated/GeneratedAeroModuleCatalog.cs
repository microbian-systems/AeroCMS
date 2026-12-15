using Aero.Modular;

namespace Aero.Cms.DefaultHost.Generated;

/// <summary>
/// Stable reflection-free module catalog populated by the AeroCMS host source generator.
/// </summary>
public static partial class GeneratedAeroModuleCatalog
{
    /// <summary>Gets the generated module manifest providers.</summary>
    public static IReadOnlyList<IModuleManifestProvider> Providers { get; } = CreateProviders();

    /// <summary>Gets the flattened module descriptors used by the default host profile.</summary>
    public static IReadOnlyList<ModuleDescriptor> Descriptors { get; } =
        Providers.SelectMany(provider => provider.GetDescriptors()).ToArray();

    private static IReadOnlyList<IModuleManifestProvider> CreateProviders()
    {
        var providers = new List<IModuleManifestProvider>();
        PopulateProviders(providers);
        return providers;
    }

    static partial void PopulateProviders(List<IModuleManifestProvider> providers);
}
