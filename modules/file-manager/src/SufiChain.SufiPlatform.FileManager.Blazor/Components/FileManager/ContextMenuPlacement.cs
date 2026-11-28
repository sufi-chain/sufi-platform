using System;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;

public static class ContextMenuPlacement
{
    public const double Margin = 8;

    public static (double X, double Y) Clamp(
        double x,
        double y,
        double width,
        double height,
        double viewportWidth,
        double viewportHeight,
        double margin = Margin)
    {
        var left = x;
        var top = y;
        if (left + width > viewportWidth - margin)
        {
            left = Math.Max(margin, viewportWidth - width - margin);
        }

        if (top + height > viewportHeight - margin)
        {
            top = Math.Max(margin, viewportHeight - height - margin);
        }

        if (left < margin)
        {
            left = margin;
        }

        if (top < margin)
        {
            top = margin;
        }

        return (left, top);
    }
}
