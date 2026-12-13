using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Templates;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public class ContactOnboardingService : IContactOnboardingService, ITransientDependency
{
    protected IContactRepository ContactRepository { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IClock Clock { get; }
    protected ISettingProvider SettingProvider { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected INotificationPublisher NotificationPublisher { get; }

    public ContactOnboardingService(
        IContactRepository contactRepository,
        ICurrentTenant currentTenant,
        IClock clock,
        ISettingProvider settingProvider,
        IDistributedEventBus distributedEventBus,
        INotificationPublisher notificationPublisher)
    {
        ContactRepository = contactRepository;
        CurrentTenant = currentTenant;
        Clock = clock;
        SettingProvider = settingProvider;
        DistributedEventBus = distributedEventBus;
        NotificationPublisher = notificationPublisher;
    }

    public virtual async Task<Contact> ResolveContactAsync(string invitationToken)
    {
        if (string.IsNullOrWhiteSpace(invitationToken))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationNotFound);
        }

        var contact = await ContactRepository.FindByInvitationTokenAsync(invitationToken);

        if (contact == null)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationNotFound);
        }

        if (contact.InvitationRevokedAt != null)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationRevoked);
        }

        if (contact.InvitationExpiresAt.HasValue && contact.InvitationExpiresAt <= Clock.Now)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationExpired);
        }

        return contact;
    }

    public virtual async Task<string> ResolveEmailAsync(string invitationToken, string userName, string? userProvidedEmail)
    {
        if (!string.IsNullOrWhiteSpace(userProvidedEmail))
        {
            return userProvidedEmail;
        }

        var contact = await ResolveContactAsync(invitationToken);
        if (!string.IsNullOrWhiteSpace(contact.Email))
        {
            return contact.Email;
        }

        var domain = await GetDefaultEmailDomainAsync();
        return $"{userName}@{domain}";
    }

    public virtual async Task<string> GetDefaultEmailDomainAsync()
    {
        return await SettingProvider.GetOrNullAsync(ContactsSettingNames.Onboarding.DefaultEmailDomain)
            ?? "onboarding.local";
    }

    public virtual async Task<string> GetAppNameAsync()
    {
        return "SufiCRM";
    }

    public virtual async Task SendCredentialsAsync(string phone, string userName, string password)
    {
        var templateName = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Onboarding.CredentialsTemplateName)
            ?? ContactsInvitationTemplateDefinitionProvider.OnboardingCredentialsKey;

        await NotificationPublisher.PublishAsync(new NotificationEnvelope
        {
            Source = "SufiCRM.Contacts",
            Category = "Onboarding.Credentials",
            Channels = NotificationChannels.Sms,
            Recipients = new List<NotificationRecipient>
            {
                new() { PhoneNumber = phone }
            },
            TemplateName = templateName,
            TemplateData = new Dictionary<string, object>
            {
                { "userName", userName },
                { "password", password }
            }
        });
    }

    public virtual async Task TransferSessionToUserAsync(string invitationToken, Guid sessionId, Guid userId)
    {
        var contact = await ResolveContactAsync(invitationToken);

        using (CurrentTenant.Change(contact.TenantId))
        {
            contact.LinkUser(userId);
            await ContactRepository.UpdateAsync(contact);
        }
    }

    public virtual async Task RevokeInvitationTokenAsync(string invitationToken)
    {
        if (!await SettingProvider.IsTrueAsync(ContactsSettingNames.Onboarding.RevokeTokenOnCompletion))
        {
            return;
        }

        var contact = await ResolveContactAsync(invitationToken);
        using (CurrentTenant.Change(contact.TenantId))
        {
            contact.RevokeInvitation(Clock.Now);
            await ContactRepository.UpdateAsync(contact);
        }
    }
}
