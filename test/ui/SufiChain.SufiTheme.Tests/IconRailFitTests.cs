using SufiChain.SufiTheme.Blazor.Components.Layout;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class IconRailFitTests
{
    private const int Header = 64;
    private const int FooterChrome = 32;
    private const int Avatar = 40;
    private const int NavChrome = 24;
    private const int Gap = 4;
    private const int Toolbar = 4;
    private const int Modules = 8;

    [Fact]
    public void TallRail_StaysNormal()
    {
        var fit = Resolve(800);

        Assert.Equal(IconRailFitMode.Normal, fit.Mode);
        Assert.Equal(Modules, fit.VisibleModuleCount);
        Assert.False(fit.FoldsToolbar(Toolbar));
    }

    [Fact]
    public void SlightlyShortRail_UsesCompactIcons()
    {
        var fit = Resolve(600);

        Assert.Equal(IconRailFitMode.Compact, fit.Mode);
        Assert.Equal(Modules, fit.VisibleModuleCount);
        Assert.False(fit.FoldsToolbar(Toolbar));
    }

    [Fact]
    public void ShorterRail_FoldsUtilities()
    {
        var fit = Resolve(500);

        Assert.Equal(IconRailFitMode.CompactFolded, fit.Mode);
        Assert.Equal(Modules, fit.VisibleModuleCount);
        Assert.True(fit.FoldsToolbar(Toolbar));
    }

    [Fact]
    public void VeryShortRail_ReservesLastSlotForMore()
    {
        var fit = Resolve(400);

        Assert.Equal(IconRailFitMode.CompactFoldedOverflow, fit.Mode);
        Assert.Equal(4, fit.VisibleModuleCount);
        Assert.True(fit.FoldsToolbar(Toolbar));
    }

    [Fact]
    public void SingleUtility_DoesNotFold()
    {
        var fit = IconRailFit.Resolve(400, Header, FooterChrome, Avatar, NavChrome, toolbarCount: 1, Modules, Gap);

        Assert.Equal(IconRailFitMode.CompactFoldedOverflow, fit.Mode);
        Assert.False(fit.FoldsToolbar(1));
    }

    [Fact]
    public void HiddenRail_KeepsEveryModule()
    {
        var fit = IconRailFit.Resolve(0, Header, FooterChrome, Avatar, NavChrome, Toolbar, Modules, Gap);

        Assert.Equal(IconRailFitMode.Normal, fit.Mode);
        Assert.Equal(Modules, fit.VisibleModuleCount);
    }

    private static IconRailFitResult Resolve(int railHeight) =>
        IconRailFit.Resolve(railHeight, Header, FooterChrome, Avatar, NavChrome, Toolbar, Modules, Gap);
}
