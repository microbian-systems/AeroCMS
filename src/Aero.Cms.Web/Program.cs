using Aero.Cms.Modules.Commerce.Client;
using Aero.Cms.Hosting.Defaults;
using Aero.Cms.Modules.Identity;
using Aero.Cms.Web.Bootstrap;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

var builder = WebApplication.CreateBuilder(args);

// The standalone Aero CMS executable owns its authentication defaults. Embedded consumers keep
// their existing defaults because the public hosting facade deliberately preserves host policy.
builder.Services.AddAuthentication(authentication =>
{
    authentication.DefaultScheme = ManagerRecoveryDefaults.ManagerScheme;
    authentication.DefaultAuthenticateScheme = ManagerRecoveryDefaults.ManagerScheme;
    authentication.DefaultChallengeScheme = ManagerRecoveryDefaults.ManagerScheme;
    authentication.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
});
builder.Services.AddAuthorization(authorization =>
{
    authorization.DefaultPolicy = new AuthorizationPolicyBuilder(ManagerRecoveryDefaults.ManagerScheme)
        .RequireAuthenticatedUser()
        .Build();
});

var configuredSettingsDirectory = builder.Configuration["AeroCms:Configuration:SettingsDirectory"];
var setupSettingsDirectory = string.IsNullOrWhiteSpace(configuredSettingsDirectory)
    ? builder.Environment.ContentRootPath
    : Path.GetFullPath(configuredSettingsDirectory, builder.Environment.ContentRootPath);
if (Path.GetRelativePath(builder.Environment.ContentRootPath, setupSettingsDirectory) != ".")
{
    Directory.CreateDirectory(setupSettingsDirectory);
    var persistedSettingsPath = Path.Combine(setupSettingsDirectory, $"appsettings.{builder.Environment.EnvironmentName}.json");
    var sources = builder.Configuration.Sources;
    builder.Configuration.AddJsonFile(persistedSettingsPath, optional: true, reloadOnChange: false);
    var persistedSource = sources[^1];
    sources.RemoveAt(sources.Count - 1);
    var operatorOverrides = sources.ToList().FindLastIndex(source =>
        source is EnvironmentVariablesConfigurationSource { Prefix: null or "" });
    sources.Insert(operatorOverrides < 0 ? sources.Count : operatorOverrides, persistedSource);
}

await builder
    .AddAeroCms(AeroCmsDefaultCatalog.Catalog)
    .WithSetupSettingsDirectory(setupSettingsDirectory)
    .RegisterHostAsync<Program>();
builder.Services.AddAeroCommerceClient();

var app = builder.Build();
app.Logger.LogInformation("Starting AeroCMS {Version} ({Revision})",
    AppContext.GetData("Microbians.Version"), AppContext.GetData("Microbians.Revision"));

app.UseAeroCms();
app.MapAeroCms();
app.UseAeroCmsTerminalPipeline();

await app.RunAsync();
