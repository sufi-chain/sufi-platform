using SufiChain.SufiTheme.Blazor.Components.Layout;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class RailFlyoutTests
{
    [Fact]
    public void UnpinnedFlyout_DoesNotAddContentOffsetClass()
    {
        Assert.False(RailFlyout.ReservesContentWidth(pinned: false));
        Assert.True(RailFlyout.ReservesContentWidth(pinned: true));
        var css = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        var pinned = css.IndexOf(".sufi-dual-sidebar--pinned ~ .sufi-app-shell__content-wrapper", StringComparison.Ordinal);
        Assert.True(pinned > 0);
        var block = css[pinned..(pinned + 400)];
        Assert.Contains("margin-left", block);
        Assert.DoesNotContain(":hover ~ .sufi-app-shell__content-wrapper .sufi-app-shell__main,\n[dir=\"ltr\"]", css);
        Assert.Contains(".sufi-dual-sidebar--pinned ~ .sufi-app-shell__content-wrapper .sufi-app-shell__main", css);
        Assert.Contains("position: absolute", css);
    }

    [Fact]
    public void Flyout_Escape_Collapses()
    {
        Assert.True(RailFlyout.CollapseOnEscape(pinned: false));
        var source = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Components/Layout/SufiDualSidebar.razor"));
        Assert.Contains("Escape", source);
    }

    [Fact]
    public void Flyout_OutsideClick_Collapses()
    {
        Assert.True(RailFlyout.ShowBackdrop(expanded: true, pinned: false));
        Assert.True(RailFlyout.CollapseOnOutsideClick(pinned: false));
    }

    [Fact]
    public void IconRail_EnterOrSpace_OpensFlyoutAndTabsToChildLinks()
    {
        Assert.True(RailKeyboard.OpensFlyout("Enter", hasChildren: true));
        Assert.True(RailKeyboard.OpensFlyout(" ", hasChildren: true));
        Assert.False(RailKeyboard.FocusTrap);
        var layout = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Layouts/DualSidebarLayout.razor"));
        Assert.Contains("SufiTheme.focusFirstIn", layout);
        Assert.Contains("RailKeyboard.ChildLinkSelector", layout);
        Assert.DoesNotContain("tabindex=\"0\"", layout.Split("SufiDualSidebar")[0]);
        var css = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        Assert.Contains(".sufi-dual-sidebar__panel--visible", css);
        Assert.Contains("visibility: visible", css);
    }

    [Fact]
    public void IconRail_EnterOnLeaf_Navigates()
    {
        Assert.True(RailKeyboard.Navigates("Enter", hasChildren: false, url: "/panel/helpdesk"));
        Assert.False(RailKeyboard.OpensFlyout("Enter", hasChildren: false));
        Assert.False(RailKeyboard.Navigates("Tab", hasChildren: false, url: "/panel/helpdesk"));
    }

    [Fact]
    public void RailItem_ReClickSelected_CollapsesFlyout()
    {
        Assert.True(RailFlyout.CollapseOnReClick(alreadySelected: true, pinned: false, expanded: true));
        Assert.False(RailFlyout.CollapseOnReClick(alreadySelected: false, pinned: false, expanded: true));
    }

    [Fact]
    public void Pinned_UnaffectedByEscAndOutsideClick()
    {
        Assert.False(RailFlyout.CollapseOnEscape(pinned: true));
        Assert.False(RailFlyout.CollapseOnOutsideClick(pinned: true));
        Assert.False(RailFlyout.ShowBackdrop(expanded: true, pinned: true));
        Assert.False(RailFlyout.CollapseOnReClick(alreadySelected: true, pinned: true, expanded: true));
    }
}
