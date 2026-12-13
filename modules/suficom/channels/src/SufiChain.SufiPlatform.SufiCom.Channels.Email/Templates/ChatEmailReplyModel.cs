using System.Net;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;

public class ChatEmailReplyModel
{
    public string operator_name { get; set; } = string.Empty;

    public string message_body { get; set; } = string.Empty;

    public string session_title { get; set; } = string.Empty;

    public string session_id { get; set; } = string.Empty;
}

public static class ChatEmailReplyContent
{
    public static ChatEmailReplyModel Create(
        string? operatorName,
        string? messageBody,
        string? sessionTitle,
        Guid sessionId,
        string supportFallback,
        string conversationFallback)
    {
        return new ChatEmailReplyModel
        {
            operator_name = string.IsNullOrWhiteSpace(operatorName) ? supportFallback : operatorName.Trim(),
            message_body = messageBody ?? string.Empty,
            session_title = string.IsNullOrWhiteSpace(sessionTitle) ? conversationFallback : sessionTitle.Trim(),
            session_id = sessionId.ToString()
        };
    }

    public static string Subject(string? sessionTitle, string fallback)
    {
        var title = string.IsNullOrWhiteSpace(sessionTitle) ? fallback : sessionTitle.Trim();
        return title.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? title : "Re: " + title;
    }

    public static string? References(string? threadId, string? inReplyTo)
    {
        var ids = new List<string>();
        Add(ids, threadId);
        Add(ids, inReplyTo);
        return ids.Count == 0 ? null : string.Join(' ', ids);
    }

    private static void Add(List<string> ids, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var normalized = EmailThreadResolver.NormalizeMessageId(value);
        if (normalized.Length == 0 || ids.Contains(normalized, StringComparer.Ordinal))
        {
            return;
        }

        ids.Add(normalized);
    }

    public static string ToHtml(string plainText)
    {
        return WebUtility.HtmlEncode(plainText).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br>\n", StringComparison.Ordinal);
    }
}
