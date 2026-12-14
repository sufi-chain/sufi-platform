using System;
using System.Collections.Generic;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Helpers for extracting notification correlation data from message metadata.
/// </summary>
public static class ChannelMessageAuditMetadataHelper
{
    public const string NotificationIdKey = "NotificationId";
    public const string SourceKey = "Source";
    public const string CategoryKey = "Category";

    public static Guid ResolveNotificationId(Dictionary<string, object>? metadata)
    {
        if (metadata != null &&
            metadata.TryGetValue(NotificationIdKey, out var value) &&
            value is Guid guid)
        {
            return guid;
        }

        if (metadata != null &&
            metadata.TryGetValue(NotificationIdKey, out value) &&
            value is string text &&
            Guid.TryParse(text, out var parsed))
        {
            return parsed;
        }

        return Guid.NewGuid();
    }

    public static string? ResolveSource(Dictionary<string, object>? metadata)
    {
        return metadata != null && metadata.TryGetValue(SourceKey, out var value)
            ? value?.ToString()
            : null;
    }

    public static string? ResolveCategory(Dictionary<string, object>? metadata)
    {
        return metadata != null && metadata.TryGetValue(CategoryKey, out var value)
            ? value?.ToString()
            : null;
    }

    public static ExtraPropertyDictionary ToExtraProperties(Dictionary<string, object>? metadata)
    {
        var extraProperties = new ExtraPropertyDictionary();
        if (metadata == null)
        {
            return extraProperties;
        }

        foreach (var metadataProperty in metadata)
        {
            extraProperties[metadataProperty.Key] = metadataProperty.Value;
        }

        return extraProperties;
    }
}
