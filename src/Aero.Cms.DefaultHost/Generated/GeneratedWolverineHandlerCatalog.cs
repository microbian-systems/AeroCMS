using Wolverine;

namespace Aero.Cms.DefaultHost.Generated;

/// <summary>
/// Stable reflection-free Wolverine handler catalog populated by source generation.
/// </summary>
public static partial class GeneratedWolverineHandlerCatalog
{
    /// <summary>Registers all generated Wolverine handlers.</summary>
    public static void Register(WolverineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Discovery.DisableConventionalDiscovery();
        RegisterGenerated(options);
    }

    static partial void RegisterGenerated(WolverineOptions opts);
}
