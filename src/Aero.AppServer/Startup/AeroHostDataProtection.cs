using Aero.Secrets;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Aero.AppServer.Startup;

/// <summary>Host-owned browser and bootstrap-secret protection available before runtime DI is built.</summary>
/// <remarks>The consuming host owns the instances and their backing repositories and certificates.</remarks>
public sealed class AeroHostDataProtection(IDataProtectionProvider browserProvider, ISecretManager secretManager)
{
    /// <summary>Protects browser and framework payloads in the setup and runtime hosts.</summary>
    public IDataProtectionProvider BrowserProvider { get; } = browserProvider ?? throw new ArgumentNullException(nameof(browserProvider));

    /// <summary>Protects bootstrap values written by setup and read during runtime registration.</summary>
    public ISecretManager SecretManager { get; } = secretManager ?? throw new ArgumentNullException(nameof(secretManager));

    /// <summary>Gets the single preconstructed override when the host explicitly selected one.</summary>
    public static AeroHostDataProtection? Find(IServiceCollection services)
    {
        var registrations = services.Where(service => service.ServiceType == typeof(AeroHostDataProtection)).ToArray();
        return registrations.Length switch
        {
            0 => null,
            1 when registrations[0].ImplementationInstance is AeroHostDataProtection protection => protection,
            _ => throw new InvalidOperationException("Aero host data protection requires a single preconstructed instance.")
        };
    }

    /// <summary>Installs the same provider instances in the selected host.</summary>
    public void RegisterProviders(IServiceCollection services)
    {
        services.RemoveAll<IDataProtectionProvider>();
        services.AddSingleton(BrowserProvider);
        services.RemoveAll<ISecretManager>();
        services.AddSingleton(SecretManager);
    }
}
