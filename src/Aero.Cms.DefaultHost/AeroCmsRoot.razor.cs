using System.Security.Claims;
using Aero.Cms.Contracts.Models;
using Aero.Cms.Contracts.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Aero.Cms.DefaultHost;

/// <summary>
/// Package-owned root component for the default AeroCMS manager host profile.
/// </summary>
public partial class AeroCmsRoot : IDisposable
{
    private PersistingComponentStateSubscription _subscription;

    /// <summary>Gets or sets the state persistence service.</summary>
    [Inject]
    public PersistentComponentState PersistentState { get; set; } = default!;

    /// <summary>Gets or sets the authentication-state provider.</summary>
    [Inject]
    public AuthenticationStateProvider AuthProvider { get; set; } = default!;

    /// <summary>Gets or sets the request context accessor.</summary>
    [Inject]
    public IHttpContextAccessor HttpContextAccessor { get; set; } = default!;

    /// <summary>Gets or sets the shared manager application state.</summary>
    [Inject]
    public AppState AppState { get; set; } = default!;

    /// <summary>Gets or sets the consuming ASP.NET Core host environment.</summary>
    [Inject]
    public IWebHostEnvironment HostEnvironment { get; set; } = default!;

    /// <summary>
    /// Gets the consuming application's scoped-CSS bundle name. ASP.NET Core
    /// folds referenced Razor class-library styles into the entry application's
    /// bundle rather than exposing a DefaultHost-specific bundle transitively.
    /// </summary>
    protected string ScopedStylesheetAssetName => $"{HostEnvironment.ApplicationName}.styles.css";

    /// <summary>Gets the render mode selected for this request.</summary>
    protected InteractiveWebAssemblyRenderMode InteractiveRenderMode { get; private set; } = new(prerender: true);

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        var httpContext = HttpContextAccessor.HttpContext;
        var isAuthenticatedManagerRequest = httpContext?.Request.Path.StartsWithSegments("/manager") == true
            && httpContext.User.Identity?.IsAuthenticated == true;
        InteractiveRenderMode = new InteractiveWebAssemblyRenderMode(prerender: !isAuthenticatedManagerRequest);

        if (isAuthenticatedManagerRequest)
        {
            return;
        }

        var authState = await AuthProvider.GetAuthenticationStateAsync();
        if (authState.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var user = authState.User;
        var roles = user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList();

        _subscription = PersistentState.RegisterOnPersisting(() =>
        {
            PersistentState.PersistAsJson("ClientAuthState", new ClientAuthState(
                long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0,
                user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                user.FindFirstValue(ClaimTypes.Email),
                roles));
            return Task.CompletedTask;
        }, InteractiveRenderMode);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _subscription.Dispose();
        GC.SuppressFinalize(this);
    }
}
