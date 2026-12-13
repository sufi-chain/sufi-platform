namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// A site that already loads <c>livechat-widget.js</c> does not also get the built-in launcher.
/// </summary>
public static class LiveChatWidgetEmbed
{
    public const string ScriptName = "livechat-widget.js";

    public static bool Contains(params string?[] sources)
    {
        foreach (var source in sources)
        {
            if (!string.IsNullOrEmpty(source)
                && source.Contains(ScriptName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
