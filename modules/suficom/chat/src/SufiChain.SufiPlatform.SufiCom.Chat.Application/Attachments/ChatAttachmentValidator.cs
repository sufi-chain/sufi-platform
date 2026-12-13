using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

[Authorize]
public class ChatAttachmentValidator : ChatAppService, IChatAttachmentValidator
{
    protected IFileStorageIntegrationService FileStorageIntegrationService { get; }

    protected IPermissionChecker PermissionChecker { get; }

    public ChatAttachmentValidator(
        IFileStorageIntegrationService fileStorageIntegrationService,
        IPermissionChecker permissionChecker)
    {
        FileStorageIntegrationService = fileStorageIntegrationService;
        PermissionChecker = permissionChecker;
    }

    public virtual async Task<ChatAttachmentValidationResult> ValidateAsync(
        Guid sessionId,
        IReadOnlyList<Guid> attachmentFileIds,
        CancellationToken cancellationToken = default)
    {
        await EnsureCanSendMessagesAsync();

        if (attachmentFileIds.Count == 0)
        {
            return new ChatAttachmentValidationResult();
        }

        var allowOperatorGallery =
            await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableOperatorGallery) &&
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply);

        var distinctIds = attachmentFileIds.Distinct().ToList();
        long totalBytes = 0;

        foreach (var attachmentFileId in distinctIds)
        {
            var file = await FileStorageIntegrationService.GetAsync(attachmentFileId);

            if (!string.Equals(file.StructureKey, ChatFileStructureKeys.Attachments, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException(ChatErrorCodes.InvalidAttachment);
            }

            if (!allowOperatorGallery &&
                (!string.Equals(file.EntityType, ChatEntityTypes.Session, StringComparison.OrdinalIgnoreCase) ||
                 file.EntityId != sessionId))
            {
                throw new BusinessException(ChatErrorCodes.InvalidAttachment);
            }

            totalBytes += file.SizeInBytes;
        }

        return new ChatAttachmentValidationResult
        {
            Count = distinctIds.Count,
            TotalBytes = totalBytes
        };
    }
}
