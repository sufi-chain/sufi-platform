using System.Net;
using System.Text;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Components;

/// <summary>
/// Generates copy-paste embed snippets for a LiveChat inbox: public page URL and
/// the lazy brandable script widget. The host supplies the public base URL.
/// </summary>
public static class LiveChatEmbedSnippet
{
    public const string PublicPagePath = "/support/chat";

    public const string WidgetScriptPath =
        "/_content/SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor/js/livechat-widget.js";

    private static readonly JsonSerializerOptions ConfigJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    /// <summary>Standalone public page URL (direct linking, no embed).</summary>
    public static string BuildPublicPageUrl(string publicBaseUrl, string embedToken)
    {
        return $"{NormalizeBase(publicBaseUrl)}{PublicPagePath}?embedToken={Uri.EscapeDataString(embedToken)}";
    }

    /// <summary>Script-tag snippet that injects the lazy brandable widget.</summary>
    public static string BuildScriptSnippet(
        string publicBaseUrl,
        string embedToken,
        LiveChatWidgetOptions? options = null)
    {
        var baseUrl = NormalizeBase(publicBaseUrl);
        var token = embedToken?.Trim() ?? string.Empty;
        // data-livechat-config colour keys: primaryColor, textColor, accent, background, surface, theme.
        // Example palette: {"theme":"dark","primaryColor":"#7c3aed","accent":"#22d3ee","background":"#050712","surface":"rgba(255, 255, 255, 0.06)"}
        var cfg = options ?? LiveChatWidgetOptions.CreateDefault();
        var configJson = JsonSerializer.Serialize(cfg, ConfigJsonOptions);
        var encodedConfig = WebUtility.HtmlEncode(configJson);

        return new StringBuilder()
            .Append("<script src=\"")
            .Append(baseUrl)
            .Append(WidgetScriptPath)
            .Append("\"")
            .AppendLine()
            .Append("        data-livechat-base=\"")
            .Append(WebUtility.HtmlEncode(baseUrl))
            .Append("\"")
            .AppendLine()
            .Append("        data-livechat-token=\"")
            .Append(WebUtility.HtmlEncode(token))
            .Append("\"")
            .AppendLine()
            .Append("        data-livechat-config=\"")
            .Append(encodedConfig)
            .Append("\"")
            .AppendLine()
            .AppendLine("        async></script>")
            .ToString();
    }

    /// <summary>Legacy iframe snippet (kept for compatibility; admin UI uses script).</summary>
    public static string BuildIframeSnippet(string publicBaseUrl, string embedToken)
    {
        var url = BuildPublicPageUrl(publicBaseUrl, embedToken);
        return new StringBuilder()
            .AppendLine($"<iframe src=\"{url}\"")
            .AppendLine("        style=\"width:380px;height:580px;border:0;\"")
            .AppendLine("        title=\"Live Chat\" allow=\"clipboard-write\">")
            .AppendLine("</iframe>")
            .ToString();
    }

    private static string NormalizeBase(string publicBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            return string.Empty;
        }

        return publicBaseUrl.TrimEnd('/');
    }
}
