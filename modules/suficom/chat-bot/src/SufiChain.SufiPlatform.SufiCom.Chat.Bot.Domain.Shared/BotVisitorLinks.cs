namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public static class BotVisitorLinks
{
    public static bool HasHost(string? hostRoot) => !string.IsNullOrWhiteSpace(hostRoot);

    public static string Absolute(string? hostRoot, string path)
    {
        if (!HasHost(hostRoot))
        {
            return path;
        }

        return hostRoot!.TrimEnd('/') + path;
    }
}
