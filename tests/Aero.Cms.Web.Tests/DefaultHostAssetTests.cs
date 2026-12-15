using FluentAssertions;

namespace Aero.Cms.Web.Tests;

public sealed class DefaultHostAssetTests
{
    [Test]
    public async Task Default_host_root_references_and_publishes_its_scoped_css_bundle()
    {
        var repositoryRoot = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var rootComponentPath = Path.Combine(
            repositoryRoot,
            "src",
            "Aero.Cms.DefaultHost",
            "AeroCmsRoot.razor");
        var rootComponent = await File.ReadAllTextAsync(rootComponentPath);

        rootComponent.Should().Contain("@Assets[ScopedStylesheetAssetName]");

        var standaloneWebManifestPath = Path.Combine(
            AppContext.BaseDirectory,
            "Aero.Cms.Web.staticwebassets.endpoints.json");
        var standaloneWebManifest = await File.ReadAllTextAsync(standaloneWebManifestPath);

        standaloneWebManifest.Should().Contain("Aero.Cms.Web.styles.css");
    }
}
