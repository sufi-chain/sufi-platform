using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.Identity;

namespace SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Engines;

/// <summary>
/// MVP notification dispatcher. Resolves recipients via the framework
/// <see cref="INotificationRecipientResolver"/>, applies per-event channel preferences
/// and Communication feature gates, then publishes a single <see cref="NotificationEnvelope"/>
/// through the framework <see cref="INotificationPublisher"/>. The publisher fans the
/// envelope out into channel ETOs that the pro <c>SufiChain.Communication</c> module delivers.
///
/// Ticketing references only <c>SufiChain.SufiPlatform.SufiCom</c> (framework) — never the pro
/// Communication module, <c>IEmailSender</c>, provider SDKs, or credentials. When the Communication
/// module is absent (no <see cref="INotificationPublisher"/> registered) the dispatcher
/// silently no-ops. All exceptions are swallowed so notification dispatch never breaks
/// ticket automation. Replaces <c>NullNotificationDispatcher</c>.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(INotificationDispatcher))]
public class DefaultNotificationDispatcher : INotificationDispatcher, ITransientDependency
{
    /// <summary>
    /// Feature names that gate channel delivery. These mirror the pro
    /// <c>SufiChain.Communication</c> <c>MessagingFeatures</c> constants; checked by string so
    /// Ticketing does not reference the pro module. When the Communication module is absent the
    /// features are undefined and <c>IFeatureChecker</c> returns <c>false</c>, dropping the
    /// channel — matching the graceful-degradation matrix in the spec.
    /// </summary>
    protected static class ChannelFeatureNames
    {
        public const string MessagingEnable = "Communication.Enable";
        public const string EmailEnable = "Communication.Email.Enable";
        public const string Sms = "Communication.Sms";
        public const string Voice = "Communication.Voice";
    }

    private readonly IServiceProvider _serviceProvider;
    private readonly INotificationPreferenceProvider _preferenceProvider;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringLocalizerFactory _stringLocalizerFactory;
    private readonly ILogger<DefaultNotificationDispatcher> _logger;

    public DefaultNotificationDispatcher(
        IServiceProvider serviceProvider,
        INotificationPreferenceProvider preferenceProvider,
        ICurrentTenant currentTenant,
        IStringLocalizerFactory stringLocalizerFactory,
        ILogger<DefaultNotificationDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _preferenceProvider = preferenceProvider;
        _currentTenant = currentTenant;
        _stringLocalizerFactory = stringLocalizerFactory;
        _logger = logger;
    }

    public virtual async Task DispatchAsync(TicketNotificationContext context, CancellationToken cancellationToken = default)
    {
        if (context == null || string.IsNullOrWhiteSpace(context.EventName))
        {
            return;
        }

        try
        {
            var publisher = _serviceProvider.GetService<INotificationPublisher>();
            if (publisher == null)
            {
                _logger.LogDebug(
                    "INotificationPublisher not registered (Communication module absent); " +
                    "skipping notification for ticket {TicketId} event {Event}.",
                    context.TicketId, context.EventName);
                return;
            }

            var recipients = await ResolveRecipientsAsync(context, cancellationToken);
            if (recipients.Count == 0)
            {
                _logger.LogDebug(
                    "No recipients resolved for ticket {TicketId} event {Event}; skipping.",
                    context.TicketId, context.EventName);
                return;
            }

            var channels = await _preferenceProvider.GetChannelsAsync(
                context.EventName,
                context.ProjectId,
                cancellationToken);
            channels = await ApplyFeatureGatesAsync(channels, context.TenantId, cancellationToken);

            if (channels == NotificationChannels.None)
            {
                _logger.LogDebug(
                    "All notification channels disabled for event {Event}; skipping.",
                    context.EventName);
                return;
            }

            if (channels.HasFlag(NotificationChannels.Email) ||
                channels.HasFlag(NotificationChannels.Sms) ||
                channels.HasFlag(NotificationChannels.Voice))
            {
                await AttachDeliveryAddressesAsync(recipients, cancellationToken);
            }

            var envelope = BuildEnvelope(context, channels, recipients);
            using (_currentTenant.Change(context.TenantId))
            {
                await publisher.PublishAsync(envelope, cancellationToken);
            }

            _logger.LogInformation(
                "Dispatched notification {NotificationId} for ticket {TicketId} event {Event} on channels {Channels}.",
                envelope.NotificationId, context.TicketId, context.EventName, channels);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed dispatching notification for ticket {TicketId} event {Event}.",
                context.TicketId, context.EventName);
        }
    }

    protected virtual async Task<List<NotificationRecipient>> ResolveRecipientsAsync(
        TicketNotificationContext context,
        CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetService<INotificationRecipientResolver>();
        if (resolver != null)
        {
            return await resolver.ResolveAsync(BuildRecipientRequest(context), cancellationToken);
        }

        var fallback = new List<NotificationRecipient>();
        foreach (var userId in TicketNotificationAudience.ExplicitUserIds(context))
        {
            fallback.Add(new NotificationRecipient { UserId = userId });
        }

        return fallback;
    }

    /// <summary>
    /// The platform publisher sends in-app mail by user id and email by address.
    /// Explicit recipients (mentions and watchers) start as user ids; copy the address
    /// from Identity so an enabled Email channel is actually published.
    /// </summary>
    protected virtual async Task AttachDeliveryAddressesAsync(
        List<NotificationRecipient> recipients,
        CancellationToken cancellationToken)
    {
        var users = _serviceProvider.GetService<IIdentityUserRepository>();
        if (users == null || recipients.Count == 0)
        {
            return;
        }

        var ids = recipients
            .Where(recipient => recipient.UserId.HasValue && string.IsNullOrWhiteSpace(recipient.Email))
            .Select(recipient => recipient.UserId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var found = await users.GetListByIdsAsync(ids, cancellationToken: cancellationToken);
        var byId = found.ToDictionary(user => user.Id);
        foreach (var recipient in recipients)
        {
            if (recipient.UserId is not Guid userId || !byId.TryGetValue(userId, out var user))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(recipient.Email) && !string.IsNullOrWhiteSpace(user.Email))
            {
                recipient.Email = user.Email;
            }

            if (string.IsNullOrWhiteSpace(recipient.PhoneNumber) && !string.IsNullOrWhiteSpace(user.PhoneNumber))
            {
                recipient.PhoneNumber = user.PhoneNumber;
            }
        }
    }

    protected virtual NotificationRecipientRequest BuildRecipientRequest(TicketNotificationContext context)
    {
        var roles = new List<NotificationRecipientRole>();

        if (context.RequesterUserId.HasValue)
        {
            roles.Add(new NotificationRecipientRole
            {
                Role = TicketRecipientRoles.Requester,
                UserId = context.RequesterUserId.Value,
                EntityId = context.TicketId
            });
        }

        if (context.AssigneeId.HasValue && context.AssigneeId != context.RequesterUserId)
        {
            roles.Add(new NotificationRecipientRole
            {
                Role = TicketRecipientRoles.Assignee,
                UserId = context.AssigneeId.Value,
                EntityId = context.TicketId
            });
        }

        if (context.OrganizationUnitId.HasValue)
        {
            roles.Add(new NotificationRecipientRole
            {
                Role = TicketRecipientRoles.OuManager,
                EntityId = context.OrganizationUnitId.Value
            });
        }

        return new NotificationRecipientRequest
        {
            TenantId = context.TenantId,
            Roles = context.LimitToExtraRecipients ? [] : roles,
            ExplicitUserIds = TicketNotificationAudience.ExplicitUserIds(context)
        };
    }

    protected virtual async Task<NotificationChannels> ApplyFeatureGatesAsync(
        NotificationChannels channels,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        if (channels == NotificationChannels.None)
        {
            return channels;
        }

        var featureChecker = _serviceProvider.GetService<IFeatureChecker>();
        if (featureChecker == null)
        {
            return channels;
        }

        using (_currentTenant.Change(tenantId))
        {
            if (!await featureChecker.IsEnabledAsync(ChannelFeatureNames.MessagingEnable))
            {
                channels &= ~(NotificationChannels.Email | NotificationChannels.Sms | NotificationChannels.Voice);
            }

            if (channels.HasFlag(NotificationChannels.Email) &&
                !await featureChecker.IsEnabledAsync(ChannelFeatureNames.EmailEnable))
            {
                channels &= ~NotificationChannels.Email;
            }

            if (channels.HasFlag(NotificationChannels.Sms) &&
                !await featureChecker.IsEnabledAsync(ChannelFeatureNames.Sms))
            {
                channels &= ~NotificationChannels.Sms;
            }

            if (channels.HasFlag(NotificationChannels.Voice) &&
                !await featureChecker.IsEnabledAsync(ChannelFeatureNames.Voice))
            {
                channels &= ~NotificationChannels.Voice;
            }
        }

        return channels;
    }

    protected virtual NotificationEnvelope BuildEnvelope(
        TicketNotificationContext context,
        NotificationChannels channels,
        List<NotificationRecipient> recipients)
    {
        var title = !string.IsNullOrWhiteSpace(context.Message)
            ? context.Message!
            : BuildLocalizedTitle(context);

        return new NotificationEnvelope
        {
            NotificationId = Guid.NewGuid(),
            TenantId = context.TenantId,
            Source = TicketingConsts.NotificationSource,
            Category = context.EventName,
            Channels = channels,
            Recipients = recipients,
            TemplateName = $"Ticketing.{context.EventName}",
            TemplateData = BuildTemplateData(context),
            InboxTitle = title,
            InboxBody = context.Message,
            Severity = MapSeverity(context.EventName),
            Url = TicketingConsts.BuildAdminTicketDetailUrl(context.TicketId),
            EmailFromDisplayName = ResolveEmailFromDisplayName()
        };
    }

    protected virtual string? ResolveEmailFromDisplayName()
    {
        var ticketing = _stringLocalizerFactory.CreateByResourceNameOrNull("Ticketing");
        if (ticketing == null)
        {
            return null;
        }

        LocalizedString label = ticketing["EmailSender:DisplayName"];
        return label.ResourceNotFound || string.IsNullOrWhiteSpace(label.Value)
            ? null
            : label.Value;
    }

    protected virtual string BuildLocalizedTitle(TicketNotificationContext context)
    {
        using (CultureHelper.Use(CultureInfo.CurrentUICulture))
        {
            var ticketing = _stringLocalizerFactory.CreateByResourceNameOrNull("Ticketing");
            if (ticketing == null)
            {
                return $"Ticket {context.TicketNumber}: {context.EventName}";
            }

            var eventKey = $"TicketEventType:{context.EventName}";
            LocalizedString eventLabel = ticketing[eventKey];
            var eventText = !eventLabel.ResourceNotFound
                && !string.IsNullOrWhiteSpace(eventLabel.Value)
                && !string.Equals(eventLabel.Value, eventKey, StringComparison.Ordinal)
                    ? eventLabel.Value.Trim()
                    : context.EventName;

            LocalizedString title = ticketing["Notification:TicketTitle", context.TicketNumber, eventText];
            if (!title.ResourceNotFound && !string.IsNullOrWhiteSpace(title.Value))
            {
                return title.Value.Trim();
            }

            return $"Ticket {context.TicketNumber}: {eventText}";
        }
    }

    protected virtual Dictionary<string, object> BuildTemplateData(TicketNotificationContext context)
    {
        var data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            [TicketingConsts.NotificationTicketIdKey] = context.TicketId.ToString("D"),
            [TicketingConsts.NotificationTicketNumberKey] = context.TicketNumber,
            [TicketingConsts.NotificationPortalUrlKey] =
                TicketingConsts.BuildPortalTicketDetailUrl(context.TicketId),
            ["EventName"] = context.EventName,
            ["Priority"] = context.Priority.ToString()
        };

        if (context.RequesterUserId.HasValue)
        {
            data["RequesterUserId"] = context.RequesterUserId.Value.ToString("D");
        }

        if (context.AssigneeId.HasValue)
        {
            data["AssigneeId"] = context.AssigneeId.Value.ToString("D");
        }

        if (!string.IsNullOrWhiteSpace(context.Message))
        {
            data["Message"] = context.Message;
        }

        return data;
    }

    protected virtual NotificationSeverity MapSeverity(string eventName)
    {
        return eventName switch
        {
            nameof(TicketEventType.SlaBreached) => NotificationSeverity.Error,
            nameof(TicketEventType.Escalated) => NotificationSeverity.Error,
            nameof(TicketEventType.SlaAtRisk) => NotificationSeverity.Warning,
            nameof(TicketEventType.Resolved) => NotificationSeverity.Success,
            nameof(TicketEventType.Closed) => NotificationSeverity.Success,
            _ => NotificationSeverity.Info
        };
    }

    protected static class TicketRecipientRoles
    {
        public const string Requester = "Requester";
        public const string Assignee = "Assignee";
        public const string OuManager = "OuManager";
    }
}
