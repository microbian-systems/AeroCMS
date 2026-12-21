using Aero.Core.Logging;
using Aero.AppServer.Startup;
using Aero.Cms.Core;
using Aero.Secrets;
using Aero.Models.Entities;
using AeroDB.Sable;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SurrealDb.Embedded.SurrealKv;
using TickerQ.Dashboard.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.Utilities;
using TickerQ.Utilities.Entities;
using Wolverine;


namespace Aero.AppServer;

// todo - move the aero.appserver project to its own sln and git repo for max config options. it can also be used as standalone
// library for hosting the core services (orleans, marten, etc.) without the web server if desired.  This will also allow
// us to target netstandard for the library and net10 for the web server project, which is currently not possible with them
// combined in one project.  Can be combined with Aero.Modular (like aero.cms uses)

/// <summary>
/// Provides host registration and middleware extensions for AeroCMS infrastructure.
/// </summary>
public static class AeroAppServerExtensions
{
    private static readonly object TickerOptionsKey = new();

    /// <summary>Configure the host's single scheduler before TickerQ binds its runtime partition.</summary>
    public static IHostApplicationBuilder ConfigureAeroTickerQ(this IHostApplicationBuilder builder,
        Action<TickerOptionsBuilder<TimeTickerEntity, CronTickerEntity>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        if (builder.Services.Any(d => d.ServiceType == typeof(SchedulerOptionsBuilder))
            || !builder.Properties.TryAdd(TickerOptionsKey, configure))
            throw new InvalidOperationException("Configure AeroCMS TickerQ once, before application server registration.");
        return builder;
    }

    /// <summary>
    /// Adds Aero application server services (Orleans, AeroDB, TickerQ, Wolverine).
    /// Wolverine handler and grain assembly discovery are driven by source-generated
    /// catalogs passed as callbacks — no AppDomain assembly scanning is performed.
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="configureWolverine">
    /// Optional callback to configure Wolverine options.
    /// The main host call site passes <c>GeneratedWolverineHandlerCatalog.Register</c>,
    /// which disables conventional discovery and registers only the source-generated
    /// handler types via explicit <c>IncludeType&lt;T&gt;()</c> calls.
    /// When null, conventional discovery is disabled and no handlers are registered.
    /// </param>
    /// <param name="configureGrains">
    /// Optional callback to configure the Orleans silo builder for grain assembly
    /// registration. The host passes a callback that adds each module's grain
    /// assembly via <c>ISiloBuilder.ConfigureApplicationParts()</c>.
    /// Mirrors the Wolverine callback pattern. When null, this method does not
    /// register any additional module grain assemblies.
    /// </param>
    /// <returns>The same builder after infrastructure registrations have been added.</returns>
    /// <remarks>
    /// This method resolves bootstrap secrets immediately, creates the embedded database directory
    /// when selected, and registers local database/cache hosted services conditionally. The TickerQ
    /// dashboard is disabled by default and fails closed unless an enabling host supplies credentials.
    /// </remarks>
    public static Task<IHostApplicationBuilder> AddAeroApplicationServer(
        this IHostApplicationBuilder builder,
        Action<WolverineOptions>? configureWolverine = null,
        Action<ISiloBuilder>? configureGrains = null,
        bool configureAeroLogging = true)
    {
        var services = builder.Services;
        var config = builder.Configuration;
        var env = builder.Environment;

        if (configureAeroLogging)
        {
            builder.AddAeroLogging();
        }

        services.AddOptions<AeroDbOptions>()
            .BindConfiguration("Aero:Embedded");

        services.AddHostedService<AeroLifetimeObserver>();
        services.AddSingleton<IInfrastructureReadinessSnapshot, InfrastructureReadinessSnapshot>();
        services.AddSingleton<IMultiStartupSignal, MultiStartupSignal>();
        services.AddSingleton<IRuntimeStartupCoordinator, RuntimeStartupCoordinator>();
        var hostProtection = AeroHostDataProtection.Find(services);
        if (hostProtection is null)
        {
            services.AddSingleton(DataProtectionCertificateBootstrapper.ResolveSettings(config));
            services.AddSingleton<ISecretManager>(_ => DataProtectionCertificateBootstrapper.CreateSecretManager(config));
        }
        else
        {
            hostProtection.RegisterProviders(services);
        }

        var resolver = new InfrastructureConnectionStringResolver(config);
        var resolved = resolver.Resolve(hostProtection?.SecretManager);
        services.AddSingleton(resolved);

        if (resolved.DatabaseMode.Equals("Embedded", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHostedService<AeroEmbeddedDbService>();
        }

        if (resolved.CacheMode.Equals(AeroAppServerConstants.LocalCacheMode, StringComparison.OrdinalIgnoreCase))
        {
            services.AddHostedService<AeroCacheService>();
        }


        services.AddOrleans(opts =>
        {
            opts.UseLocalhostClustering();
            configureGrains?.Invoke(opts);
        });

        services.AddTickerQ(opts =>
        {
            opts.UseApplicationNamespace(config["AeroCms:TickerQ:ApplicationNamespace"] ?? "aerocms");
            var certificatePath = config["AeroCms:TickerQ:LicensePath"];
            if (!string.IsNullOrWhiteSpace(certificatePath))
            {
                opts.UseLicense(certificatePath);
            }
            opts.SeedCronTickers((crons, provider) =>
            {
                foreach (var declareCron in provider.GetServices<Action<CronTickerSeedBuilder<CronTickerEntity>>>())
                {
                    declareCron(crons);
                }
            });

            if (builder.Properties.TryGetValue(TickerOptionsKey, out var configure))
                ((Action<TickerOptionsBuilder<TimeTickerEntity, CronTickerEntity>>)configure!)(opts);

            if (config.GetValue<bool>("AeroCms:TickerQ:Dashboard:Enabled"))
            {
                var username = config["AeroCms:TickerQ:Dashboard:Username"];
                var password = config["AeroCms:TickerQ:Dashboard:Password"];
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException(
                        "AEROCMS_TICKERQ_CREDENTIALS_REQUIRED: Enabling the TickerQ dashboard requires host-owned username and password configuration.");
                }

                opts.AddDashboard(dashboard =>
                {
                    dashboard.SetBasePath("/manager/jobs");
                    dashboard.WithBasicAuth(username, password);
                });
            }
        });

        // Register AeroDB (SurrealDB) document store
        if (services.Any(static descriptor =>
                descriptor.ServiceType == typeof(IDocumentStore) && !descriptor.IsKeyedService))
        {
            throw new InvalidOperationException(
                "AEROCMS_SABLE_OWNERSHIP_AMBIGUOUS: Aero CMS owns the unkeyed IDocumentStore registration. Remove the host registration or use a keyed secondary store.");
        }

        services.AddAeroDB(opts =>
        {
            opts.Namespace = resolved.DatabaseNamespace;
            opts.Database = resolved.DatabaseName;

            if (resolved.DatabaseMode.Equals("Embedded", StringComparison.OrdinalIgnoreCase))
            {
                var dataPath = Path.Combine(env.ContentRootPath, "App_Data", "aerodb-surrealkv")
                    .Replace(Path.DirectorySeparatorChar, '/');
                Directory.CreateDirectory(dataPath);
                opts.ClientFactory = () => new SurrealDbKvClient(dataPath);
            }
            else
            {
                opts.Endpoint = resolved.DatabaseConnectionString;
                if (!resolved.DatabaseUnauthenticated)
                {
                    opts.Username = resolved.DatabaseUsername;
                    opts.Password = resolved.DatabasePassword;
                }
            }

            // Schema configuration
            opts.Schema.For<AeroRole>()
                .TableName(Schemas.Tables.Roles)
                .Identity(x => x.Id);
            opts.Schema.For<AeroUser>()
                .TableName(Schemas.Tables.Users)
                .Identity(x => x.Id);
            opts.Schema.For<ApiAccountModel>()
                .TableName(Schemas.Tables.ApiAccounts)
                .Identity(x => x.Id);
            // Enable event sourcing with string stream IDs
            opts.Events.StreamIdentity = StreamIdentity.AsString;
        });

        // Wolverine — handler discovery is driven by the source-generated
        // GeneratedWolverineHandlerCatalog callback, which disables conventional
        // discovery and includes only explicitly registered handler types.
        // When no callback is provided, conventional discovery is still disabled
        // and no handler scanning occurs (safe default: empty handler set).
        services.AddWolverine(ExtensionDiscovery.ManualOnly, opts =>
        {
            opts.UseRuntimeCompilation();
            opts.Discovery.DisableConventionalDiscovery();
            ConfigureSableSessionCodeGeneration(opts);
            configureWolverine?.Invoke(opts);
        });

        return Task.FromResult(builder);
    }

    internal static void ConfigureSableSessionCodeGeneration(WolverineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Sable sessions are scoped and created by asynchronous store-backed
        // factories. Wolverine cannot statically model those opaque registrations,
        // so allow only these session abstractions to be resolved from the
        // per-message scope while keeping the global fail-closed policy intact.
        options.CodeGeneration.AlwaysUseServiceLocationFor<IQuerySession>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IDocumentSession>();
    }

    /// <summary>
    /// Adds the TickerQ dashboard middleware to the application pipeline.
    /// </summary>
    /// <param name="app">The application whose middleware pipeline is being configured.</param>
    /// <returns>The same application instance for further pipeline configuration.</returns>
public static WebApplication UseAeroApplicationServer(this WebApplication app)
    {
        app.UseTickerQ();
        return app;
    }
}
