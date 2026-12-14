using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiAI.Features;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.FileManager.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

[Authorize]
public class ChatComposerCapabilitiesAppService : ChatAppService, IChatComposerCapabilitiesAppService
{
    new IFeatureChecker FeatureChecker { get; }

    protected IPermissionChecker PermissionChecker { get; }

    public ChatComposerCapabilitiesAppService(
        IFeatureChecker featureChecker,
        IPermissionChecker permissionChecker)
    {
        FeatureChecker = featureChecker;
        PermissionChecker = permissionChecker;
    }

    public virtual async Task<ChatComposerCapabilitiesDto> GetAsync(Guid? sessionId = null)
    {
        var attachmentsEnabled = await IsAttachmentFeatureEnabledAsync();
        var richComposer = await CanUseRichComposerAsync();
        var operatorHooshvare = await CanUseOperatorHooshvareAsync(sessionId);

        var maxFiles = await SettingProvider.GetAsync<int>(ChatSettingNames.Attachments.MaxFilesPerMessage);
        if (maxFiles <= 0)
        {
            maxFiles = ChatSettingDefaults.MaxFilesPerMessage;
        }

        var maxVoiceSeconds = await SettingProvider.GetAsync<int>(ChatSettingNames.Attachments.MaxVoiceRecordingSeconds);
        if (maxVoiceSeconds <= 0)
        {
            maxVoiceSeconds = ChatSettingDefaults.MaxVoiceRecordingSeconds;
        }

        var allowedFileTypes = ParseAllowedFileTypes(
            await SettingProvider.GetOrNullAsync(ChatSettingNames.Attachments.AllowedFileTypes));

        // Authenticated users (operators and signed-in visitors) share the same toolbox
        // gates: Chat.Attachments feature + attachment settings (defaults: enabled).
        var enableFileAttachments = await SettingProvider.IsTrueAsync(ChatSettingNames.General.EnableFileAttachments);
        var enableLocation = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableLocationSharing);
        var enableVoice = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableVoiceMessages);
        var enableGallery = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableOperatorGallery);

        var canPickGallery = richComposer &&
                             operatorHooshvare &&
                             enableGallery &&
                             attachmentsEnabled &&
                             enableFileAttachments &&
                             await PermissionChecker.IsGrantedAsync(FileManagerPermissions.FileItems.Default);

        return new ChatComposerCapabilitiesDto
        {
            CanUseRichComposer = richComposer,
            CanAttachFiles = richComposer && attachmentsEnabled && enableFileAttachments,
            CanShareLocation = richComposer && enableLocation,
            CanRecordVoice = richComposer && enableVoice && attachmentsEnabled && enableFileAttachments,
            CanPickFromGallery = canPickGallery,
            CanUseOperatorHooshvare = operatorHooshvare,
            MaxFilesPerMessage = maxFiles,
            MaxVoiceRecordingSeconds = maxVoiceSeconds,
            AllowedFileTypes = allowedFileTypes
        };
    }

    protected virtual async Task<bool> IsAttachmentFeatureEnabledAsync()
    {
        return await FeatureChecker.IsEnabledAsync(ChatFeatures.Enable) &&
               await FeatureChecker.IsEnabledAsync(ChatFeatures.Attachments);
    }

    protected virtual Task<bool> CanUseRichComposerAsync()
    {
        return Task.FromResult(CurrentUser.IsAuthenticated);
    }

    protected virtual async Task<bool> CanUseOperatorHooshvareAsync(Guid? sessionId)
    {
        if (!CurrentUser.IsAuthenticated)
        {
            return false;
        }

        if (!await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply))
        {
            return false;
        }

        if (!await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled))
        {
            return false;
        }

        return await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Enable) &&
               await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Workspaces) &&
               await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Chat);
    }

    protected virtual ChatAttachmentAllowedFileTypes ParseAllowedFileTypes(string? value)
    {
        return int.TryParse(value, out var flags)
            ? (ChatAttachmentAllowedFileTypes)flags
            : ChatAttachmentAllowedFileTypes.All;
    }
}
