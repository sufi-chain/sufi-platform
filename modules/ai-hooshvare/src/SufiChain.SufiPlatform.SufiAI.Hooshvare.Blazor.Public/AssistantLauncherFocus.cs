namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

/// <summary>
/// Phone and wide-shell threshold shared with the layout script.
/// 768px counts as phone (<c>window.innerWidth &lt;= 768</c>), per D-20.
/// The launcher hide rule is the matching CSS query <c>@media (max-width: 768px)</c>.
/// </summary>
public static class AssistantLauncherFocus
{
    /// <summary>
    /// Inclusive phone maximum, in CSS pixels. Widths above 768 stay on the wide shell.
    /// </summary>
    public const int WideShellMinWidthPx = 768;

    public static bool IsPhoneShell(int viewportWidthPx) =>
        viewportWidthPx <= WideShellMinWidthPx;

    public static bool IsDismissKey(string? key) =>
        string.Equals(key, "Escape", StringComparison.Ordinal) ||
        string.Equals(key, "Esc", StringComparison.Ordinal);
}
