namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public static class ChatInboxSessionQuery
{
    public static bool ShouldSelect(Guid? query, Guid? applied, Guid? selected)
    {
        if (query is not Guid sessionId || sessionId == Guid.Empty)
        {
            return false;
        }

        if (query == applied || selected == sessionId)
        {
            return false;
        }

        return true;
    }

    public static string WithSession(string uri, Guid sessionId)
    {
        var baseUri = uri ?? string.Empty;
        var hash = string.Empty;
        var hashAt = baseUri.IndexOf('#');
        if (hashAt >= 0)
        {
            hash = baseUri.Substring(hashAt);
            baseUri = baseUri.Substring(0, hashAt);
        }

        var question = baseUri.IndexOf('?');
        var path = question >= 0 ? baseUri.Substring(0, question) : baseUri;
        var query = question >= 0 ? baseUri.Substring(question + 1) : string.Empty;
        var pairs = new List<string>();
        if (query.Length > 0)
        {
            foreach (var part in query.Split('&'))
            {
                if (part.Length == 0 || part.StartsWith("session=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                pairs.Add(part);
            }
        }

        pairs.Add("session=" + sessionId.ToString("D"));
        return path + "?" + string.Join("&", pairs) + hash;
    }
}
