using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

public class HooshvareModelSelectionTests
{
    private static readonly Guid RouteId = Guid.Parse("8b6c2f0e-3d4a-4f1b-9e7c-5a2d1c0b9f33");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Selection_off_publishes_null_even_for_a_selectable_default_route(bool routeIsUserSelectable)
    {
        // #340: Writer/SiteBuilder disallow selection; publishing the default route id made the server throw.
        Assert.Null(HooshvareModelSelection.ImplicitModelConfigurationId(false, RouteId, routeIsUserSelectable));
    }

    [Fact]
    public void Selection_on_publishes_a_selectable_route()
    {
        Assert.Equal(RouteId, HooshvareModelSelection.ImplicitModelConfigurationId(true, RouteId, true));
    }

    [Fact]
    public void Selection_on_does_not_publish_a_route_that_cannot_be_chosen()
    {
        Assert.Null(HooshvareModelSelection.ImplicitModelConfigurationId(true, RouteId, false));
        Assert.Null(HooshvareModelSelection.ImplicitModelConfigurationId(true, null, true));
        Assert.Null(HooshvareModelSelection.ImplicitModelConfigurationId(true, Guid.Empty, true));
    }

    [Fact]
    public void Picker_opens_when_selection_is_on_and_the_workspace_has_a_selectable_route()
    {
        Assert.True(HooshvareModelSelection.ShouldRenderPicker(true, Guid.NewGuid(), 1));
        Assert.True(HooshvareModelSelection.ShouldRenderPicker(true, Guid.NewGuid(), 2));
        Assert.False(HooshvareModelSelection.ShouldRenderPicker(true, Guid.NewGuid(), 0));
        Assert.False(HooshvareModelSelection.ShouldRenderPicker(true, Guid.Empty, 2));
        Assert.False(HooshvareModelSelection.ShouldRenderPicker(false, Guid.NewGuid(), 2));
    }

    [Fact]
    public void Selector_uses_the_shared_rule_and_reloads_when_selection_is_toggled()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareModelSelector.razor.cs"));

        Assert.Contains("var implicitId = HooshvareModelSelection.ImplicitModelConfigurationId(", source, StringComparison.Ordinal);
        Assert.Contains("HooshvareModelSelection.ShouldRenderPicker(", source, StringComparison.Ordinal);
        Assert.Contains("_loadedAllowUserModelSelection != AllowUserModelSelection", source, StringComparison.Ordinal);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
