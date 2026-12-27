using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Settings;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

[Authorize(ContactsPermissions.Contacts.SendInvitation)]
public class ContactInvitationSettingsAppService : SufiApplicationService, IContactInvitationSettingsAppService
{
    protected ILiveChatInboxAppService LiveChatInboxes { get; }

    protected ISettingManager SettingManager { get; }

    protected IShortLinkPublicOriginResolver PublicOrigins { get; }

    public ContactInvitationSettingsAppService(
        ILiveChatInboxAppService liveChatInboxes,
        ISettingManager settingManager,
        IShortLinkPublicOriginResolver publicOrigins)
    {
        LiveChatInboxes = liveChatInboxes;
        SettingManager = settingManager;
        PublicOrigins = publicOrigins;
        LocalizationResource = typeof(ContactsResource);
    }

    public virtual async Task<ContactInvitationSettingsDto> GetAsync()
    {
        var dto = await BuildSettingsDtoAsync();
        var inboxId = dto.LiveChatInboxId;
        if (inboxId.HasValue && inboxId != Guid.Empty)
        {
            try
            {
                dto.OnboardingInbox = ContactInvitationInboxMapper.ToCrmDto(await LiveChatInboxes.GetAsync(inboxId.Value));
                dto.EmbedToken = dto.OnboardingInbox.EmbedToken;
                if (!dto.HelpDeskProjectId.HasValue || dto.HelpDeskProjectId == Guid.Empty)
                {
                    dto.HelpDeskProjectId = dto.OnboardingInbox.ProjectId;
                }
            }
            catch (EntityNotFoundException)
            {
                dto.LiveChatInboxId = null;
                dto.OnboardingInbox = null;
                dto.EmbedToken = null;
            }
        }

        return dto;
    }

    public virtual async Task<ContactInvitationSettingsDto> UpdateAsync(UpdateContactInvitationSettingsDto input)
    {
        await SaveSettingsAsync(input);
        await SaveBinderAsync(input.HelpDeskProjectId, input.LiveChatInboxId);
        return await GetAsync();
    }

    protected virtual async Task SaveBinderAsync(Guid? projectId, Guid? inboxId)
    {
        if (!inboxId.HasValue || inboxId == Guid.Empty)
        {
            await SetSettingAsync(ContactsSettingNames.Invitation.HelpDeskProjectId, string.Empty);
            await SetSettingAsync(ContactsSettingNames.Invitation.LiveChatInboxId, string.Empty);
            return;
        }

        LiveChatInboxConfigDto inbox;
        try
        {
            inbox = await LiveChatInboxes.GetAsync(inboxId.Value);
        }
        catch (EntityNotFoundException)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        if (projectId.HasValue && projectId != Guid.Empty && inbox.ProjectId != projectId.Value)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        await SetSettingAsync(ContactsSettingNames.Invitation.HelpDeskProjectId, inbox.ProjectId.ToString("D"));
        await SetSettingAsync(ContactsSettingNames.Invitation.LiveChatInboxId, inbox.Id.ToString("D"));
    }

    protected virtual async Task<ContactInvitationSettingsDto> BuildSettingsDtoAsync()
    {
        var fallbackTemplate = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.TemplateName)
            ?? InvitationChannelTemplatesHelper.DefaultTemplateName;
        var channels = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.Channels) ?? "Email";
        var channelTemplatesJson = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.ChannelTemplates);

        return new ContactInvitationSettingsDto
        {
            Enabled = await SettingProvider.IsTrueAsync(ContactsSettingNames.Invitation.Enabled),
            Channels = channels,
            AvailableChannels = await GetAvailableChannelsAsync(),
            ExpirationDays = await SettingProvider.GetAsync<int>(
                ContactsSettingNames.Invitation.ExpirationDays,
                defaultValue: ContactsConsts.DefaultInvitationExpirationDays),
            TemplateName = fallbackTemplate,
            ChannelTemplates = InvitationChannelTemplatesHelper.Parse(channelTemplatesJson, fallbackTemplate),
            AcceptUrlTemplate = NormalizeAcceptUrlTemplate(
                await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.AcceptUrlTemplate)),
            PublicChatUrlTemplate = InvitationDestinationUrls.Preview(
                NormalizeAcceptUrlTemplate(await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.AcceptUrlTemplate)),
                await PublicOrigins.GetOriginAsync()),
            HelpDeskProjectId = ParseGuid(await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.HelpDeskProjectId)),
            LiveChatInboxId = ParseGuid(await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.LiveChatInboxId))
        };
    }

    protected virtual async Task<List<InvitationChannelOptionDto>> GetAvailableChannelsAsync()
    {
        return new List<InvitationChannelOptionDto>
        {
            new()
            {
                Name = nameof(NotificationChannels.Email),
                IsAvailable = await IsEmailChannelAvailableAsync()
            },
            new()
            {
                Name = nameof(NotificationChannels.Sms),
                IsAvailable = await IsSmsChannelAvailableAsync()
            },
            new()
            {
                Name = nameof(NotificationChannels.Voice),
                IsAvailable = await IsVoiceChannelAvailableAsync()
            },
            new()
            {
                Name = nameof(NotificationChannels.InApp),
                IsAvailable = await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Enable)
            }
        };
    }

    protected virtual async Task<bool> IsEmailChannelAvailableAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailEnable) &&
            !await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel))
        {
            return false;
        }

        return await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.Enabled);
    }

    protected virtual async Task<bool> IsSmsChannelAvailableAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Sms))
        {
            return false;
        }

        return await SettingProvider.IsTrueAsync(SufiComSettingNames.SmsChannel.Enabled);
    }

    protected virtual async Task<bool> IsVoiceChannelAvailableAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Voice) &&
            !await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.VoiceChannel))
        {
            return false;
        }

        return await SettingProvider.IsTrueAsync(SufiComSettingNames.VoiceChannel.Enabled);
    }

    protected virtual async Task SaveSettingsAsync(UpdateContactInvitationSettingsDto input)
    {
        var channels = await NormalizeChannelsAsync(input.Channels);
        var selectedChannels = channels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var fallbackTemplate = string.IsNullOrWhiteSpace(input.TemplateName)
            ? InvitationChannelTemplatesHelper.DefaultTemplateName
            : input.TemplateName.Trim();
        var channelTemplates = InvitationChannelTemplatesHelper.Normalize(
            input.ChannelTemplates,
            fallbackTemplate,
            selectedChannels);

        // Keep TemplateName as the first selected channel's template for backward compatibility.
        var primaryTemplate = selectedChannels.Length > 0
            ? InvitationChannelTemplatesHelper.ResolveTemplate(channelTemplates, selectedChannels[0], fallbackTemplate)
            : fallbackTemplate;

        await SetSettingAsync(ContactsSettingNames.Invitation.Enabled, input.Enabled.ToString());
        await SetSettingAsync(ContactsSettingNames.Invitation.Channels, channels);
        await SetSettingAsync(ContactsSettingNames.Invitation.ExpirationDays, input.ExpirationDays.ToString());
        await SetSettingAsync(ContactsSettingNames.Invitation.TemplateName, primaryTemplate);
        await SetSettingAsync(
            ContactsSettingNames.Invitation.ChannelTemplates,
            InvitationChannelTemplatesHelper.Serialize(channelTemplates, primaryTemplate));
        var acceptUrlTemplate = NormalizeAcceptUrlTemplate(input.AcceptUrlTemplate);
        InvitationDestinationUrls.EnsureValidTemplate(acceptUrlTemplate);
        await SetSettingAsync(
            ContactsSettingNames.Invitation.AcceptUrlTemplate,
            acceptUrlTemplate);
    }

    protected virtual async Task<string> NormalizeChannelsAsync(string? channels)
    {
        var available = (await GetAvailableChannelsAsync())
            .Where(c => c.IsAvailable)
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var selected = (channels ?? string.Empty)
            .Split(',', ';')
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p) && available.Contains(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return selected.Count == 0
            ? available.Contains(nameof(NotificationChannels.Email))
                ? nameof(NotificationChannels.Email)
                : available.FirstOrDefault() ?? nameof(NotificationChannels.Email)
            : string.Join(",", selected);
    }

    protected virtual Task SetSettingAsync(string name, string value)
    {
        return SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }

    protected static Guid? ParseGuid(string? value)
        => Guid.TryParse(value, out var parsed) && parsed != Guid.Empty ? parsed : null;

    protected virtual string NormalizeAcceptUrlTemplate(string? acceptUrlTemplate)
    {
        if (string.IsNullOrWhiteSpace(acceptUrlTemplate) ||
            acceptUrlTemplate.Contains("/onboarding/c", StringComparison.OrdinalIgnoreCase))
        {
            return GetDefaultAcceptUrlTemplate();
        }

        return acceptUrlTemplate.Trim();
    }

    protected virtual string GetDefaultAcceptUrlTemplate()
    {
        return "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}";
    }
}
