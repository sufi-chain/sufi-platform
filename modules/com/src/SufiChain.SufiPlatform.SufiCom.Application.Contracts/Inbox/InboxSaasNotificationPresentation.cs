using System;
using System.Globalization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Relocalizes "SufiSaas" inbox rows (AI credit notices) for the current UI culture.
/// Stored English titles stay as a fallback for older rows that have no key.
/// </summary>
public static class InboxSaasNotificationPresentation
{
    public const string SourceName = "SufiSaas";
    public const string ResourceName = "SufiSaas";
    public const string CategoryName = "AiCredits";
    public const string TitleKeyProperty = "TitleKey";
    public const string BodyKeyProperty = "BodyKey";
    public const string TenantNameProperty = "TenantName";

    public const string HostLimitTitlePrefix = "Tenant Sufi Run Credit exhausted: ";
    public const string LegacyHostLimitTitlePrefix = "Tenant AI credits exhausted: ";
    public const string HostLimitBodyPrefix = "Tenant ";
    public const string HostLimitBodySuffix = " has used 100% of its Sufi Run Credit this period.";
    public const string LegacyHostLimitBodySuffix = " has used 100% of its AI credits this period.";

    public static void ApplyDisplay(InboxNotificationDto dto, IStringLocalizerFactory stringLocalizerFactory)
    {
        if (dto == null ||
            stringLocalizerFactory == null ||
            !string.Equals(dto.Source, SourceName, StringComparison.Ordinal))
        {
            return;
        }

        using (CultureHelper.Use(CultureInfo.CurrentUICulture))
        {
            var saas = stringLocalizerFactory.CreateByResourceNameOrNull(ResourceName);
            if (saas == null)
            {
                return;
            }

            var titleKey = ReadExtra(dto, TitleKeyProperty) ?? InferTitleKey(dto.Title);
            var bodyKey = ReadExtra(dto, BodyKeyProperty) ?? InferBodyKey(dto.Body, dto.Title);
            var tenantName = ReadExtra(dto, TenantNameProperty) ?? InferTenantName(dto.Title, dto.Body);

            if (!string.IsNullOrWhiteSpace(titleKey))
            {
                dto.Title = Format(saas, titleKey, dto.Title, tenantName);
            }

            if (!string.IsNullOrWhiteSpace(bodyKey))
            {
                dto.Body = Format(saas, bodyKey, dto.Body ?? string.Empty, tenantName);
            }
        }
    }

    public static string? InferTitleKey(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        if (title.StartsWith(HostLimitTitlePrefix, StringComparison.OrdinalIgnoreCase) ||
            title.StartsWith(LegacyHostLimitTitlePrefix, StringComparison.OrdinalIgnoreCase) ||
            title.StartsWith("اعتبار صوفی یار مستأجر تمام شد:", StringComparison.Ordinal) ||
            title.StartsWith("اعتبار هوش مصنوعی مستأجر تمام شد:", StringComparison.Ordinal))
        {
            return "AiCredits:HostLimitTitle";
        }

        if (string.Equals(title, "Sufi Run Credit exhausted", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(title, "Sufi Run Credit used up", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(title, "AI credits exhausted", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(title, "AI credits used up", StringComparison.OrdinalIgnoreCase))
        {
            return "AiCredits:NoticeLimitTitle";
        }

        if (string.Equals(title, "Sufi Run Credit running low", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(title, "AI credits running low", StringComparison.OrdinalIgnoreCase))
        {
            return "AiCredits:NoticeLowTitle";
        }

        return null;
    }

    public static string? InferBodyKey(string? body, string? title)
    {
        if (InferTitleKey(title) == "AiCredits:HostLimitTitle")
        {
            return "AiCredits:HostLimitBody";
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        if (body.Contains("100%", StringComparison.Ordinal) ||
            body.Contains("reached 100%", StringComparison.OrdinalIgnoreCase))
        {
            return "AiCredits:NoticeLimitBody";
        }

        if (body.Contains("80%", StringComparison.Ordinal))
        {
            return "AiCredits:NoticeLowBody";
        }

        return null;
    }

    public static string? InferTenantName(string? title, string? body)
    {
        if (!string.IsNullOrWhiteSpace(title) &&
            title.StartsWith(HostLimitTitlePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return title[HostLimitTitlePrefix.Length..].Trim();
        }

        if (!string.IsNullOrWhiteSpace(title) &&
            title.StartsWith(LegacyHostLimitTitlePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return title[LegacyHostLimitTitlePrefix.Length..].Trim();
        }

        if (!string.IsNullOrWhiteSpace(body) &&
            body.StartsWith(HostLimitBodyPrefix, StringComparison.Ordinal) &&
            body.EndsWith(HostLimitBodySuffix, StringComparison.Ordinal))
        {
            return body[HostLimitBodyPrefix.Length..^HostLimitBodySuffix.Length].Trim();
        }

        if (!string.IsNullOrWhiteSpace(body) &&
            body.StartsWith(HostLimitBodyPrefix, StringComparison.Ordinal) &&
            body.EndsWith(LegacyHostLimitBodySuffix, StringComparison.Ordinal))
        {
            return body[HostLimitBodyPrefix.Length..^LegacyHostLimitBodySuffix.Length].Trim();
        }

        return null;
    }

    private static string Format(IStringLocalizer localizer, string key, string fallback, string? arg)
    {
        LocalizedString localized = string.IsNullOrWhiteSpace(arg)
            ? localizer[key]
            : localizer[key, arg];

        if (!localized.ResourceNotFound &&
            !string.IsNullOrWhiteSpace(localized.Value) &&
            !string.Equals(localized.Value, key, StringComparison.Ordinal))
        {
            return localized.Value.Trim();
        }

        return fallback;
    }

    private static string? ReadExtra(InboxNotificationDto dto, string key)
    {
        if (dto.ExtraProperties == null ||
            !dto.ExtraProperties.TryGetValue(key, out var raw) ||
            raw == null)
        {
            return null;
        }

        var value = Convert.ToString(raw, CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
