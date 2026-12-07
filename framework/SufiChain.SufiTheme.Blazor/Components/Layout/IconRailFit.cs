namespace SufiChain.SufiTheme.Blazor.Components.Layout;

/// <summary>
/// How the icon rail spends a short window: full size, tighter icons, a folded
/// utility button, then a More slot for the modules that still do not fit.
/// </summary>
public enum IconRailFitMode
{
    Normal = 0,
    Compact = 1,
    CompactFolded = 2,
    CompactFoldedOverflow = 3
}

/// <summary>
/// Result of <see cref="IconRailFit.Resolve"/>. <see cref="VisibleModuleCount"/> is how many
/// module icons stay on the rail, in their original order.
/// </summary>
public readonly record struct IconRailFitResult(IconRailFitMode Mode, int VisibleModuleCount)
{
    /// <summary>
    /// Folding replaces the utility buttons with one button. A single utility
    /// button is already that size, so it stays on the rail.
    /// </summary>
    public bool FoldsToolbar(int toolbarCount) =>
        toolbarCount > 1
        && Mode is IconRailFitMode.CompactFolded or IconRailFitMode.CompactFoldedOverflow;
}

/// <summary>
/// Decides the icon-rail layout from measured heights. There is no scrolling:
/// each shorter mode is used only when the previous one cannot show every module.
/// </summary>
public static class IconRailFit
{
    public const int NormalSize = 40;
    public const int CompactSize = 32;

    public static IconRailFitResult Resolve(
        int railHeight,
        int headerHeight,
        int footerChrome,
        int avatarHeight,
        int navChrome,
        int toolbarCount,
        int moduleCount,
        int gap,
        int normalSize = NormalSize,
        int compactSize = CompactSize)
    {
        moduleCount = Math.Max(0, moduleCount);
        if (railHeight <= 0 || moduleCount == 0)
        {
            return new IconRailFitResult(IconRailFitMode.Normal, moduleCount);
        }

        toolbarCount = Math.Max(0, toolbarCount);
        gap = Math.Max(0, gap);
        normalSize = Math.Max(1, normalSize);
        compactSize = Math.Max(1, compactSize);

        if (Fits(railHeight, headerHeight, footerChrome, avatarHeight, navChrome, toolbarCount, moduleCount, gap, normalSize))
        {
            return new IconRailFitResult(IconRailFitMode.Normal, moduleCount);
        }

        if (Fits(railHeight, headerHeight, footerChrome, avatarHeight, navChrome, toolbarCount, moduleCount, gap, compactSize))
        {
            return new IconRailFitResult(IconRailFitMode.Compact, moduleCount);
        }

        var foldedSlots = toolbarCount > 1 ? 1 : toolbarCount;
        if (Fits(railHeight, headerHeight, footerChrome, avatarHeight, navChrome, foldedSlots, moduleCount, gap, compactSize))
        {
            return new IconRailFitResult(IconRailFitMode.CompactFolded, moduleCount);
        }

        var slots = Capacity(railHeight, headerHeight, footerChrome, avatarHeight, navChrome, foldedSlots, gap, compactSize);
        var visible = moduleCount > slots ? Math.Max(0, slots - 1) : moduleCount;
        return new IconRailFitResult(IconRailFitMode.CompactFoldedOverflow, visible);
    }

    private static bool Fits(
        int railHeight,
        int headerHeight,
        int footerChrome,
        int avatarHeight,
        int navChrome,
        int toolbarSlots,
        int moduleCount,
        int gap,
        int size)
    {
        var needed = FooterHeight(footerChrome, avatarHeight, toolbarSlots, size, gap)
            + Math.Max(0, navChrome)
            + StackHeight(moduleCount, size, gap);
        return railHeight - Math.Max(0, headerHeight) >= needed;
    }

    private static int Capacity(
        int railHeight,
        int headerHeight,
        int footerChrome,
        int avatarHeight,
        int navChrome,
        int toolbarSlots,
        int gap,
        int size)
    {
        var available = railHeight
            - Math.Max(0, headerHeight)
            - FooterHeight(footerChrome, avatarHeight, toolbarSlots, size, gap)
            - Math.Max(0, navChrome);
        if (available < size)
        {
            return 0;
        }

        return (available + gap) / (size + gap);
    }

    private static int FooterHeight(int footerChrome, int avatarHeight, int toolbarSlots, int size, int gap) =>
        Math.Max(0, footerChrome) + Math.Max(0, avatarHeight) + StackHeight(toolbarSlots, size, gap);

    private static int StackHeight(int count, int size, int gap)
    {
        if (count <= 0)
        {
            return 0;
        }

        return count * size + (count - 1) * gap;
    }
}
