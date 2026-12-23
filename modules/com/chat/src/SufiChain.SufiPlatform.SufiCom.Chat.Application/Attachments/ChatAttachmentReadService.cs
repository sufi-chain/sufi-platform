using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public class ChatAttachmentReadService : IChatAttachmentReadService, ITransientDependency
{
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IChatParticipantRepository _participants;
    private readonly IChatMessageRepository _messages;
    private readonly IFileItemRepository _fileItems;
    private readonly IChatAttachmentContentReader _content;
    private readonly IChatRealtimeAccessChecker _accessChecker;

    public ChatAttachmentReadService(
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IChatParticipantRepository participants,
        IChatMessageRepository messages,
        IFileItemRepository fileItems,
        IChatAttachmentContentReader content,
        IChatRealtimeAccessChecker accessChecker)
    {
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _participants = participants;
        _messages = messages;
        _fileItems = fileItems;
        _content = content;
        _accessChecker = accessChecker;
    }

    public virtual async Task<ChatAttachmentLinkDto?> FindLinkAsync(Guid sessionId, Guid fileId, string? visitorToken = null)
    {
        var decision = await DecideAsync(sessionId, fileId, visitorToken);
        if (!decision.Allowed || decision.File == null)
        {
            return null;
        }

        return new ChatAttachmentLinkDto
        {
            Url = ChatAttachmentAccess.ContentPath(sessionId, fileId, TenantId(), decision.VisitorTokenForUrl),
            MimeType = decision.File.MimeType ?? string.Empty,
            FileName = decision.File.OriginalName ?? string.Empty,
            Size = decision.File.Size
        };
    }

    public virtual async Task<ChatAttachmentContentDto> ReadAsync(Guid sessionId, Guid fileId, string? visitorToken = null)
    {
        var decision = await DecideAsync(sessionId, fileId, visitorToken);
        if (!decision.Allowed)
        {
            return new ChatAttachmentContentDto();
        }

        var content = await _content.ReadAsync(fileId);
        if (content.Content == null)
        {
            return new ChatAttachmentContentDto { IsAllowed = true };
        }

        return new ChatAttachmentContentDto
        {
            IsAllowed = true,
            Content = content.Content.Content,
            MimeType = content.Content.MimeType,
            FileName = content.Content.FileName
        };
    }

    private async Task<(bool Allowed, FileItem? File, string? VisitorTokenForUrl)> DecideAsync(
        Guid sessionId,
        Guid fileId,
        string? visitorToken)
    {
        var userId = _currentUser.Id;
        string? tokenForUrl = null;
        bool canReadSession;
        if (userId.HasValue)
        {
            // Operators and session readers can open the transcript over HTTP without
            // being participants. Attachment reads must use the same session gate.
            canReadSession = await _accessChecker.CanJoinSessionAsync(sessionId);
        }
        else if (!string.IsNullOrWhiteSpace(visitorToken))
        {
            canReadSession = await _participants.IsParticipantAsync(
                sessionId,
                userId: null,
                anonymousVisitorId: visitorToken);
            tokenForUrl = canReadSession ? visitorToken : null;
        }
        else
        {
            return (false, null, null);
        }

        if (!canReadSession)
        {
            return (false, null, null);
        }

        var linked = await _messages.SessionReferencesFileAsync(sessionId, fileId);
        var file = linked ? await _fileItems.FindAsync(fileId) : null;
        var isChatAttachment = file != null &&
            string.Equals(file.StructureKey, ChatFileStructureKeys.Attachments, StringComparison.OrdinalIgnoreCase);
        var allowed = ChatAttachmentAccess.MayRead(canReadSession, linked, isChatAttachment);
        return (allowed, file, allowed ? tokenForUrl : null);
    }

    private Guid? TenantId()
    {
        return _currentTenant.IsAvailable ? _currentTenant.Id : null;
    }
}
