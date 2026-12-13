using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Splits a composer send into one envelope channel at a time and resolves each channel's template.
/// Telegram is not an envelope channel.
/// </summary>
public static class NotificationComposerFanOut
{
    public static NotificationChannels WithoutTelegram(NotificationChannels channels)
    {
        return channels & ~NotificationChannels.Telegram;
    }

    public static IReadOnlyList<NotificationChannels> Split(NotificationChannels channels)
    {
        var delivery = WithoutTelegram(channels);
        var list = new List<NotificationChannels>();
        foreach (var channel in new[]
                 {
                     NotificationChannels.InApp,
                     NotificationChannels.Email,
                     NotificationChannels.Sms,
                     NotificationChannels.Voice
                 })
        {
            if (delivery.HasFlag(channel))
            {
                list.Add(channel);
            }
        }

        return list;
    }

    public static bool HasSendableContent(SendNotificationInput input)
    {
        if (input == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(input.Title) || !string.IsNullOrWhiteSpace(input.Body))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(input.TemplateName))
        {
            return true;
        }

        return input.ChannelTemplates != null &&
               input.ChannelTemplates.Values.Any(value => !string.IsNullOrWhiteSpace(value));
    }

    /// <summary>
    /// Per-channel template when the composer supplied one. Otherwise the single shared template.
    /// </summary>
    public static string? ResolveTemplate(SendNotificationInput input, NotificationChannels channel)
    {
        if (input?.ChannelTemplates != null &&
            input.ChannelTemplates.TryGetValue(channel.ToString(), out var named) &&
            !string.IsNullOrWhiteSpace(named))
        {
            return named.Trim();
        }

        return string.IsNullOrWhiteSpace(input?.TemplateName) ? null : input.TemplateName.Trim();
    }
}
