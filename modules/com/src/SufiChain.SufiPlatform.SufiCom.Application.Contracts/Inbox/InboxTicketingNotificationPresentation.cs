using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Presentation helpers for HelpDesk Ticketing inbox rows: localized title/source
/// and panel URL backfill from metadata. Kept in SufiCom contracts so both the
/// inbox app service and SignalR notifier can apply the same display rules.
/// Values mirror <c>TicketingConsts</c> notification stamps without taking a
/// HelpDesk project reference.
/// </summary>
public static class InboxTicketingNotificationPresentation
{
    public const string SourceName = "SufiHelpDesk.Ticketing";
    public const string TicketingResourceName = "Ticketing";
    public const string TicketIdKey = "TicketId";
    public const string TicketNumberKey = "TicketNumber";
    public const string PortalUrlKey = "PortalUrl";

    public const string AdminTicketUrlFormat = "/panel/admin/helpdesk/ticketing/tickets/{0}";

    private static readonly Regex LegacyTitleTicketNumber =
        new(@"^(?:Ticket|تیکت|تذكرة)\s+(?<number>.+?)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string BuildAdminTicketUrl(Guid ticketId)
        => string.Format(CultureInfo.InvariantCulture, AdminTicketUrlFormat, ticketId);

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
            var ticketing = stringLocalizerFactory.CreateByResourceNameOrNull(TicketingResourceName);
            if (ticketing == null)
            {
                EnsureUrl(dto);
                return;
            }

            dto.Source = ResolveLocalized(ticketing, "Ticketing", dto.Source);

            var ticketNumber = ResolveTicketNumber(dto);
            var eventLabel = ResolveEventLabel(ticketing, dto.Category);
            if (!string.IsNullOrWhiteSpace(ticketNumber) && !string.IsNullOrWhiteSpace(eventLabel))
            {
                var title = ticketing["Notification:TicketTitle", ticketNumber, eventLabel];
                if (!title.ResourceNotFound && !string.IsNullOrWhiteSpace(title.Value))
                {
                    dto.Title = title.Value.Trim();
                }
            }
            else if (!string.IsNullOrWhiteSpace(eventLabel))
            {
                dto.Title = eventLabel;
            }

            EnsureUrl(dto);
        }
    }

    private static void EnsureUrl(InboxNotificationDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Url))
        {
            return;
        }

        if (TryGetExtra(dto, TicketIdKey, out var ticketIdRaw) &&
            Guid.TryParse(ticketIdRaw, out var ticketId))
        {
            dto.Url = BuildAdminTicketUrl(ticketId);
        }
    }

    private static string? ResolveTicketNumber(InboxNotificationDto dto)
    {
        if (TryGetExtra(dto, TicketNumberKey, out var fromExtra) &&
            !string.IsNullOrWhiteSpace(fromExtra))
        {
            return fromExtra.Trim();
        }

        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            return null;
        }

        var match = LegacyTitleTicketNumber.Match(dto.Title);
        return match.Success ? match.Groups["number"].Value.Trim() : null;
    }

    private static string? ResolveEventLabel(IStringLocalizer ticketing, string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return null;
        }

        return ResolveLocalized(ticketing, $"TicketEventType:{category}", category);
    }

    private static string ResolveLocalized(IStringLocalizer localizer, string key, string fallback)
    {
        LocalizedString localized = localizer[key];
        if (!localized.ResourceNotFound
            && !string.IsNullOrWhiteSpace(localized.Value)
            && !string.Equals(localized.Value, key, StringComparison.Ordinal))
        {
            return localized.Value.Trim();
        }

        return fallback;
    }

    private static bool TryGetExtra(InboxNotificationDto dto, string key, out string? value)
    {
        value = null;
        if (dto.ExtraProperties == null ||
            !dto.ExtraProperties.TryGetValue(key, out var raw) ||
            raw == null)
        {
            return false;
        }

        value = Convert.ToString(raw, CultureInfo.InvariantCulture);
        return !string.IsNullOrWhiteSpace(value);
    }
}
