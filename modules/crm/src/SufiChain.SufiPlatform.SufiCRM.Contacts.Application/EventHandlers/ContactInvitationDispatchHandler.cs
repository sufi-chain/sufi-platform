using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.EventHandlers;

public class ContactInvitationDispatchHandler :
    IDistributedEventHandler<ContactInvitationRequestedEto>,
    ITransientDependency
{
    private readonly IContactRepository _contactRepository;
    private readonly INotificationPublisher _notificationPublisher;
    private readonly ICurrentTenant _currentTenant;
    private readonly ISettingProvider _settingProvider;
    private readonly IClock _clock;
    private readonly IFeatureChecker _featureChecker;
    private readonly IStringLocalizer<ContactsResource> _localizer;

    public ContactInvitationDispatchHandler(
        IContactRepository contactRepository,
        INotificationPublisher notificationPublisher,
        ICurrentTenant currentTenant,
        ISettingProvider settingProvider,
        IClock clock,
        IFeatureChecker featureChecker,
        IStringLocalizer<ContactsResource> localizer)
    {
        _contactRepository = contactRepository;
        _notificationPublisher = notificationPublisher;
        _currentTenant = currentTenant;
        _settingProvider = settingProvider;
        _clock = clock;
        _featureChecker = featureChecker;
        _localizer = localizer;
    }

    public virtual async Task HandleEventAsync(ContactInvitationRequestedEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            var channelsValue = await _settingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.Channels) ?? "Email";
            var channelNames = ParseChannelNames(channelsValue);
            if (channelNames.Count == 0)
            {
                channelNames.Add(nameof(NotificationChannels.Email));
            }

            var fallbackTemplate = await _settingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.TemplateName)
                ?? InvitationChannelTemplatesHelper.DefaultTemplateName;
            var channelTemplates = InvitationChannelTemplatesHelper.Parse(
                await _settingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.ChannelTemplates),
                fallbackTemplate);

            var greeting = InvitationGreeting.Resolve(eventData.FirstName, eventData.Surname);
            var recipients = new List<NotificationRecipient>();
            if (!string.IsNullOrWhiteSpace(eventData.Email))
            {
                recipients.Add(new NotificationRecipient { Email = eventData.Email, DisplayName = greeting });
            }

            if (!string.IsNullOrWhiteSpace(eventData.PhoneNumber))
            {
                recipients.Add(new NotificationRecipient { PhoneNumber = eventData.PhoneNumber, DisplayName = greeting });
            }

            var templateData = new Dictionary<string, object>
            {
                { "invitationUrl", eventData.InvitationUrl },
                { "firstName", greeting },
                { "surname", eventData.Surname ?? "" }
            };

            var published = 0;
            foreach (var channelName in channelNames)
            {
                var channel = ToNotificationChannel(channelName);
                if (channel == NotificationChannels.None)
                {
                    continue;
                }

                if (channel == NotificationChannels.Email && !await EmailChannelAllowedAsync())
                {
                    continue;
                }

                await _notificationPublisher.PublishAsync(new NotificationEnvelope
                {
                    TenantId = eventData.TenantId,
                    Source = "SufiCRM.Contacts",
                    Category = "Invitation",
                    Channels = channel,
                    Recipients = recipients,
                    TemplateName = InvitationChannelTemplatesHelper.ResolveTemplate(
                        channelTemplates,
                        channelName,
                        fallbackTemplate),
                    TemplateData = templateData,
                    InboxTitle = _localizer["InvitationEmailSubject"],
                    Url = eventData.InvitationUrl
                });
                published++;
            }

            if (published == 0)
            {
                throw new BusinessException(ContactsErrorCodes.InvitationNotSent);
            }

            var contact = await _contactRepository.GetAsync(eventData.ContactId);
            contact.MarkInvitationSent(_clock.Now);
            await _contactRepository.UpdateAsync(contact);
        }
    }

    private static List<string> ParseChannelNames(string value)
    {
        return value
            .Split(',', ';')
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<bool> EmailChannelAllowedAsync()
    {
        return await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailEnable)
            || await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel);
    }

    private static NotificationChannels ToNotificationChannel(string channelName)
    {
        if (string.Equals(channelName, nameof(NotificationChannels.Email), StringComparison.OrdinalIgnoreCase))
        {
            return NotificationChannels.Email;
        }

        if (string.Equals(channelName, nameof(NotificationChannels.Sms), StringComparison.OrdinalIgnoreCase))
        {
            return NotificationChannels.Sms;
        }

        if (string.Equals(channelName, nameof(NotificationChannels.Voice), StringComparison.OrdinalIgnoreCase))
        {
            return NotificationChannels.Voice;
        }

        if (string.Equals(channelName, nameof(NotificationChannels.InApp), StringComparison.OrdinalIgnoreCase))
        {
            return NotificationChannels.InApp;
        }

        return NotificationChannels.None;
    }
}
