namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// ForeignHost maps only POST /api/telegram-bot/webhook/{bindingId}.
/// Templates that still carry {tenantId} or another path are refused.
/// </summary>
public static class TelegramWebhookUrl
{
    public const string MappedPath = "/api/telegram-bot/webhook/{bindingId}";

    public static bool TryExpand(string? template, Guid bindingId, out string url)
    {
        url = string.Empty;
        if (string.IsNullOrWhiteSpace(template))
        {
            return false;
        }

        if (template.Contains("{tenantId}", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var expanded = template.Replace("{bindingId}", bindingId.ToString("D"), StringComparison.OrdinalIgnoreCase);
        if (!Uri.TryCreate(expanded, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var expected = "/api/telegram-bot/webhook/" + bindingId.ToString("D");
        if (!string.Equals(uri.AbsolutePath.TrimEnd('/'), expected, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        url = uri.GetLeftPart(UriPartial.Path);
        return true;
    }
}
