namespace Aero.Cms.Core;

/// <summary>
/// Describes which shared endpoint surfaces are owned by the Aero CMS module host.
/// </summary>
public sealed class AeroCmsEndpointOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the Aero CMS health module maps
    /// the aggregate <c>/health</c> endpoint.
    /// </summary>
    public bool MapHealthEndpoint { get; set; } = true;
}
