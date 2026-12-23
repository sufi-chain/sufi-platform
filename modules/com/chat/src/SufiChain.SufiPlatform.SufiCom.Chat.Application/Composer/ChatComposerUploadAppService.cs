using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Data;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.Features;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

[Authorize]
public class ChatComposerUploadAppService : ChatAppService, IChatComposerUploadAppService
{
    protected IFileStorageTrustedService FileStorage { get; }

    protected IChatSessionRepository SessionRepository { get; }

    protected IChatParticipantRepository ParticipantRepository { get; }

    new IFeatureChecker FeatureChecker { get; }

    protected IDistributedEventBus DistributedEventBus { get; }

    protected ISufiAIAudioService AudioService { get; }

    protected IChatAiEnablement AiEnablement { get; }

    public ChatComposerUploadAppService(
        IFileStorageTrustedService fileStorage,
        IChatSessionRepository sessionRepository,
        IChatParticipantRepository participantRepository,
        IFeatureChecker featureChecker,
        IDistributedEventBus distributedEventBus,
        ISufiAIAudioService audioService,
        IChatAiEnablement aiEnablement)
    {
        FileStorage = fileStorage;
        SessionRepository = sessionRepository;
        ParticipantRepository = participantRepository;
        FeatureChecker = featureChecker;
        DistributedEventBus = distributedEventBus;
        AudioService = audioService;
        AiEnablement = aiEnablement;
    }

    [AllowAnonymous]
    public virtual async Task<FileReferenceDto> UploadAsync(ChatComposerUploadInput input)
    {
        await EnsureCanUploadAsync(input.SessionId, input.AnonymousVisitorId);

        if (!await FeatureChecker.IsEnabledAsync(ChatFeatures.Attachments) ||
            !await SettingProvider.IsTrueAsync(ChatSettingNames.General.EnableFileAttachments))
        {
            throw new BusinessException(ChatErrorCodes.AttachmentsDisabled);
        }

        if (input.IsVoiceRecording &&
            !await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableVoiceMessages))
        {
            throw new BusinessException(ChatErrorCodes.VoiceMessagesDisabled);
        }

        await SessionRepository.GetAsync(input.SessionId);

        // The structure lives in the caller's tenant database. Create it on use when
        // this tenant was seeded before ChatAttachments existed.
        await LazyServiceProvider.LazyGetRequiredService<ChatAttachmentStructureEnsurer>()
            .EnsureAsync();

        // Chat already decided this caller may attach. The trusted in-process upload
        // does not require a signed-in file-manager user. Anonymous LiveChat visitors
        // still present their owning visitor token on this path.
        var file = await FileStorage.UploadAsync(new FileUploadRequest
        {
            FileName = input.FileName,
            MimeType = input.MimeType,
            Content = input.Content,
            StructureKey = ChatFileStructureKeys.Attachments,
            EntityType = ChatEntityTypes.Session,
            EntityId = input.SessionId,
            AutoConfirm = true
        });

        await DistributedEventBus.PublishAsync(new ChatAttachmentUploadedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = CurrentTenant.Id,
            OccurredAt = Clock.Now,
            SessionId = input.SessionId,
            FileId = file.Id,
            FileName = file.FileName,
            MimeType = file.MimeType,
            SizeInBytes = file.SizeInBytes,
            IsVoiceRecording = input.IsVoiceRecording
        });

        return file;
    }

    public virtual async Task<ChatComposerTranscribeResultDto> TranscribeAsync(ChatComposerTranscribeInput input)
    {
        if (!CurrentUser.IsAuthenticated)
        {
            throw new BusinessException(ChatErrorCodes.VoiceMessagesDisabled);
        }

        await EnsureCanUploadAsync(input.SessionId);

        if (!await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableVoiceMessages))
        {
            throw new BusinessException(ChatErrorCodes.VoiceMessagesDisabled);
        }

        var session = await SessionRepository.GetAsync(input.SessionId);
        if (session.ConversationKind != ConversationKind.Assistant)
        {
            throw new BusinessException(ChatErrorCodes.VoiceTranscriptionRequiresAssistantSession);
        }

        if (input.Content == null || input.Content.Length == 0)
        {
            throw new BusinessException(ChatErrorCodes.TranscriptionFailed);
        }

        if (!await AiEnablement.IsInvocationAllowedAsync())
        {
            throw new BusinessException(ChatErrorCodes.AiUnavailable);
        }

        if (!await AudioService.IsAvailableAsync())
        {
            throw new BusinessException(ChatErrorCodes.TranscriptionUnavailable);
        }

        SufiAITranscriptionResponse transcript;
        try
        {
            transcript = await AudioService.TranscribeAsync(new SufiAITranscriptionRequest
            {
                WorkspaceName = session.GetAssistantWorkspaceName() ?? string.Empty,
                AudioData = input.Content,
                AudioFormat = ResolveAudioFormat(input.MimeType)
            });
        }
        catch (BusinessException exception) when (exception.Code == "AI:ProviderRequestFailed")
        {
            throw new UserFriendlyException(
                L["Chat:TranscriptionProviderFailed"].Value,
                code: ChatErrorCodes.TranscriptionFailed,
                innerException: exception);
        }

        if (string.IsNullOrWhiteSpace(transcript.Text))
        {
            throw new BusinessException(ChatErrorCodes.TranscriptionFailed);
        }

        return new ChatComposerTranscribeResultDto
        {
            Text = transcript.Text.Trim()
        };
    }

    protected virtual string ResolveAudioFormat(string? mimeType)
    {
        if (string.IsNullOrWhiteSpace(mimeType))
        {
            return "webm";
        }

        var slash = mimeType.IndexOf('/');
        var format = slash >= 0 && slash < mimeType.Length - 1
            ? mimeType[(slash + 1)..]
            : mimeType;

        var separator = format.IndexOf(';');
        if (separator >= 0)
        {
            format = format[..separator];
        }

        return string.IsNullOrWhiteSpace(format) ? "webm" : format.Trim();
    }

    /// <summary>
    /// Operators (send/inbox permissions), authenticated session participants, and
    /// anonymous LiveChat visitors who present their owning visitor token may upload.
    /// </summary>
    protected virtual async Task EnsureCanUploadAsync(Guid sessionId, string? anonymousVisitorId = null)
    {
        if (await IsGrantedAnyAsync(
                ChatPermissions.Messages.Send,
                ChatPermissions.Inbox.Reply,
                ChatPermissions.Inbox.Operator,
                ChatPermissions.Inbox.Admin,
                ChatPermissions.Sessions.Default))
        {
            return;
        }

        // Tenant filters hide the session when the circuit dropped CurrentTenant (#386).
        var session = await SessionRepository.FindAsync(sessionId);
        if (CurrentUser.Id.HasValue &&
            session != null &&
            (session.CreatorId == CurrentUser.Id ||
             await ParticipantRepository.IsParticipantAsync(sessionId, userId: CurrentUser.Id)))
        {
            return;
        }

        if (session is { AccessMode: AccessMode.PublicAnonymous, ConversationKind: ConversationKind.Support } &&
            !string.IsNullOrWhiteSpace(anonymousVisitorId) &&
            await ParticipantRepository.IsParticipantAsync(
                sessionId,
                anonymousVisitorId: anonymousVisitorId))
        {
            return;
        }

        throw new AbpAuthorizationException();
    }
}
