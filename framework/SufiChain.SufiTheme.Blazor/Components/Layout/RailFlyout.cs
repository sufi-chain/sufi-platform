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

/// <summary>
/// Keyboard activation for a rail icon. Enter and Space open a flyout when the
/// item has children, and navigate when it is a leaf. Tab is never trapped.
/// </summary>
public static class RailKeyboard
{
    public const bool FocusTrap = false;

    public const string ChildLinkSelector =
        ".sufi-dual-sidebar__panel--visible a, .sufi-dual-sidebar__panel--visible button";

    public static bool Activates(string? key) =>
        string.Equals(key, "Enter", StringComparison.Ordinal)
        || string.Equals(key, " ", StringComparison.Ordinal)
        || string.Equals(key, "Spacebar", StringComparison.Ordinal);

    public static bool OpensFlyout(string? key, bool hasChildren) =>
        Activates(key) && hasChildren;

    public static bool Navigates(string? key, bool hasChildren, string? url) =>
        Activates(key) && !hasChildren && !string.IsNullOrWhiteSpace(url);
}
