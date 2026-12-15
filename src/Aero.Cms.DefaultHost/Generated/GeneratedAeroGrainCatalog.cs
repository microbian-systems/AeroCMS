using Aero.Actors;
using Aero.Actors.Abstractions;
using Aero.Cms.Abstractions.Actors;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;

namespace Aero.Cms.DefaultHost.Generated;

/// <summary>
/// Registers the stable serializer assemblies required by the default AeroCMS Orleans profile.
/// </summary>
public static class GeneratedAeroGrainCatalog
{
    /// <summary>Configures the Orleans silo for the default host profile.</summary>
    public static void Register(ISiloBuilder silo)
    {
        ArgumentNullException.ThrowIfNull(silo);

        silo.Services.AddSerializer(serializer =>
        {
            serializer.AddAssembly(typeof(IPongGrain).Assembly);
            serializer.AddAssembly(typeof(Message).Assembly);
            serializer.AddAssembly(typeof(IAeroPageActor).Assembly);
        });
    }
}
