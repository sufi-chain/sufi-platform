namespace SufiChain.SufiTheme.Blazor.Components.Layout;

/// <summary>
/// When an unpinned rail flyout closes, and when it is allowed to push the page.
/// </summary>
public static class RailFlyout
{
    public static bool ReservesContentWidth(bool pinned) => pinned;

    public static bool CollapseOnEscape(bool pinned) => !pinned;

    public static bool CollapseOnOutsideClick(bool pinned) => !pinned;

    public static bool CollapseOnReClick(bool alreadySelected, bool pinned, bool expanded) =>
        alreadySelected && expanded && !pinned;

    public static bool ShowBackdrop(bool expanded, bool pinned) => expanded && !pinned;
}
