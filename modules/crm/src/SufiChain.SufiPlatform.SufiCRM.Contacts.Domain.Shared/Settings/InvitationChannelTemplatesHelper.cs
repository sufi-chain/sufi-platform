namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;

/// <summary>
/// Serializes invitation channel → template key maps stored in settings.
/// Format: <c>Email=Template.Key;Sms=Other.Key</c>
/// </summary>
public static class InvitationChannelTemplatesHelper
{
    public const string DefaultTemplateName = "CRM.Contacts.Invitation";

    public static Dictionary<string, string> Parse(string? value, string? fallbackTemplateName = null)
    {
        var fallback = string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? DefaultTemplateName
            : fallbackTemplateName.Trim();

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(value))
        {
            foreach (var part in value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var separatorIndex = part.IndexOf('=');
                if (separatorIndex <= 0 || separatorIndex >= part.Length - 1)
                {
                    continue;
                }

                var channel = part.Substring(0, separatorIndex).Trim();
                var template = part.Substring(separatorIndex + 1).Trim();
                if (string.IsNullOrWhiteSpace(channel) || string.IsNullOrWhiteSpace(template))
                {
                    continue;
                }

                result[channel] = template;
            }
        }

        EnsureDefaults(result, fallback);
        return result;
    }

    public static string Serialize(IReadOnlyDictionary<string, string>? templates, string? fallbackTemplateName = null)
    {
        var normalized = Normalize(templates, fallbackTemplateName);
        return string.Join(";", normalized.Select(p => p.Key + "=" + p.Value));
    }

    public static Dictionary<string, string> Normalize(
        IReadOnlyDictionary<string, string>? templates,
        string? fallbackTemplateName = null,
        IEnumerable<string>? selectedChannels = null)
    {
        var fallback = string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? DefaultTemplateName
            : fallbackTemplateName.Trim();

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (templates != null)
        {
            foreach (var pair in templates)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }

                result[pair.Key.Trim()] = pair.Value.Trim();
            }
        }

        if (selectedChannels != null)
        {
            foreach (var channel in selectedChannels)
            {
                if (string.IsNullOrWhiteSpace(channel))
                {
                    continue;
                }

                var name = channel.Trim();
                if (!result.ContainsKey(name))
                {
                    result[name] = fallback;
                }
            }
        }

        EnsureDefaults(result, fallback);
        return result;
    }

    public static string ResolveTemplate(
        IReadOnlyDictionary<string, string>? templates,
        string channelName,
        string? fallbackTemplateName = null)
    {
        var fallback = string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? DefaultTemplateName
            : fallbackTemplateName.Trim();

        if (templates != null &&
            templates.TryGetValue(channelName, out var template) &&
            !string.IsNullOrWhiteSpace(template))
        {
            return template.Trim();
        }

        return fallback;
    }

    private static void EnsureDefaults(Dictionary<string, string> templates, string fallback)
    {
        foreach (var channel in new[] { "Email", "Sms", "Voice", "InApp" })
        {
            if (!templates.ContainsKey(channel))
            {
                templates[channel] = fallback;
            }
        }
    }
}
