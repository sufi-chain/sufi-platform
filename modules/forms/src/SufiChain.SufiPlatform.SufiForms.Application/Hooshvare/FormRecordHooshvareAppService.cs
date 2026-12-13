using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

[Authorize(SufiFormsPermissions.Records.Default)]
public class FormRecordHooshvareAppService : SufiApplicationService, IFormRecordHooshvareAppService
{
    protected virtual IChatIntegrationService ComposerChat => LazyServiceProvider.LazyGetRequiredService<IChatIntegrationService>();
    protected virtual IHooshvareCatalogAppService ComposerCatalog => LazyServiceProvider.LazyGetRequiredService<IHooshvareCatalogAppService>();
    protected virtual IChatComposerCapabilitiesAppService ComposerCapabilities => LazyServiceProvider.LazyGetRequiredService<IChatComposerCapabilitiesAppService>();
    protected virtual ISufiAIMediaResolver ComposerMedia => LazyServiceProvider.LazyGetRequiredService<ISufiAIMediaResolver>();
    protected virtual ISufiAIAudioService ComposerAudio => LazyServiceProvider.LazyGetRequiredService<ISufiAIAudioService>();
    protected virtual IHooshvareRuntimeAppService Runtime => LazyServiceProvider.LazyGetRequiredService<IHooshvareRuntimeAppService>();

    private static void CheckHooshvareKey(string key)
    {
        if (key != SufiFormsHooshvareKeys.RecordAnalyst && key != SufiFormsHooshvareKeys.RecordAssistant)
            throw new AbpAuthorizationException();
    }

    public virtual async Task<Guid> CreateSessionAsync(FormRecordHooshvareSessionInput input)
    {
        CheckHooshvareKey(input.HooshvareKey);
        var hooshvare = await ComposerCatalog.GetByKeyAsync(input.HooshvareKey);
        var session = await ComposerChat.CreateSessionAsync(new CreateChatSessionInput
        {
            Title = hooshvare.DisplayName,
            AccessMode = AccessMode.Internal,
            ConversationKind = ConversationKind.Assistant,
            ChannelOrigin = ChannelOrigin.Web,
            Origin = ChatSessionOrigin.Contextual,
            AssistantId = hooshvare.Id,
            AssistantWorkspaceId = hooshvare.WorkspaceId,
            AssistantWorkspaceName = hooshvare.WorkspaceName,
            ExternalOrchestration = true,
            Participants = new List<AddChatParticipantInput>
            {
                new() { UserId = CurrentUser.Id, ParticipantKind = ChatMessageSenderKind.Operator }
            }
        });
        return session.Id;
    }

    public virtual async Task<FormRecordHooshvareReplyDto> SendAsync(FormRecordHooshvareInput input)
    {
        CheckHooshvareKey(input.HooshvareKey);
        if (input.AttachmentFileIds == null || input.AttachmentFileIds.Count > 10 ||
            input.History == null || input.History.Count > 60 ||
            input.History.Any(m => m == null || string.IsNullOrWhiteSpace(m.Content) || m.Content.Length > 32000 ||
                m.AttachmentFileIds == null || m.AttachmentFileIds.Count > 10 || (m.IsAssistant && m.AttachmentFileIds.Count > 0)))
            throw new BusinessException("SufiForms:CreatorConversationTooLong");

        var hooshvare = await ComposerCatalog.GetByKeyAsync(input.HooshvareKey);
        var conversation = await PrepareConversationAsync(input, hooshvare);
        var context = new Dictionary<string, string>
        {
            [SufiFormsHooshvareKeys.Context.FormKey] = input.FormKey
        };
        if (input.HooshvareKey == SufiFormsHooshvareKeys.RecordAssistant)
        {
            context[SufiFormsHooshvareKeys.Context.Confirmation] = input.Confirmed ? "confirmed" : "preview";
            if (!string.IsNullOrWhiteSpace(input.RecordId)) context[SufiFormsHooshvareKeys.Context.RecordId] = input.RecordId;
            if (!string.IsNullOrWhiteSpace(input.CurrentValues)) context[SufiFormsHooshvareKeys.Context.CurrentValues] = input.CurrentValues;
            if (!string.IsNullOrWhiteSpace(input.SchemaVersion)) context[SufiFormsHooshvareKeys.Context.SchemaVersion] = input.SchemaVersion;
        }

        conversation.HooshvareId = hooshvare.Id;
        conversation.SessionId = input.SessionId;
        conversation.AttachmentFileIds = input.AttachmentFileIds.ToList();
        conversation.ModelConfigurationId = input.ModelConfigurationId;
        conversation.ReasoningEffort = input.ReasoningEffort;
        conversation.PersistChatSession = input.PersistChatSession ?? hooshvare.PersistChatSession;
        conversation.MetadataJson = HooshvareRequestContextMetadata.BuildJson(context);
        var result = await Runtime.SendAsync(conversation);
        return new FormRecordHooshvareReplyDto
        {
            Message = result.Message,
            WorkspaceName = result.WorkspaceName,
            SessionId = result.SessionId,
            PersistedChatSession = conversation.PersistChatSession == true && result.SessionId.HasValue
        };
    }
    private async Task<HooshvareRuntimeRequestDto> PrepareConversationAsync(FormRecordHooshvareInput input, HooshvareCatalogItemDto configuredHooshvare)

    {

        var hasAttachments = input.AttachmentFileIds.Count > 0 || input.History.Any(m => m.AttachmentFileIds.Count > 0);

        HooshvareCatalogItemDto? hooshvare = configuredHooshvare;

        Guid? tenantId = null;

        ChatComposerCapabilitiesDto? capabilities = null;

        if (input.SessionId.HasValue)

        {

            var session = await ComposerChat.GetOwnedSessionAsync(input.SessionId.Value);

            tenantId = session.TenantId;

            if (session.AssistantId != configuredHooshvare.Id || !session.IsExternallyOrchestrated ||

                session.ConversationKind != ConversationKind.Assistant || session.Status == ChatSessionStatus.Closed)

                throw new AbpAuthorizationException();

        }

        else if (hasAttachments)

        {

            throw new BusinessException(SufiAIMediaErrorCodes.Unauthorized);

        }



        if (hasAttachments)

        {

            hooshvare = configuredHooshvare;

            capabilities = await ComposerCapabilities.GetAsync(input.SessionId);

            if (!hooshvare.AllowComposerAttachment || !capabilities.CanAttachFiles)

                throw new BusinessException(ChatErrorCodes.AttachmentsDisabled);

            if (input.AttachmentFileIds.Count > capabilities.MaxFilesPerMessage ||

                input.History.Any(m => m.AttachmentFileIds.Count > capabilities.MaxFilesPerMessage ||

                    (m.IsAssistant && m.AttachmentFileIds.Count > 0)))

                throw new BusinessException(SufiAIMediaErrorCodes.TooLarge);

        }



        var current = await PrepareMessageAsync(input.Message, input.AttachmentFileIds, input.SessionId, tenantId, hooshvare, capabilities);

        var result = new HooshvareRuntimeRequestDto { Message = current.Content, MessageContentParts = current.ContentParts };

        foreach (var message in input.History)

        {

            result.ConversationHistory.Add(message.IsAssistant

                ? new HooshvareChatMessageDto

                {

                    Role = "assistant",

                    Content = message.Content

                }

                : await PrepareMessageAsync(message.Content, message.AttachmentFileIds, input.SessionId, tenantId, hooshvare, capabilities));

        }

        return result;

    }



    private async Task<HooshvareChatMessageDto> PrepareMessageAsync(string text, List<Guid> fileIds,

        Guid? sessionId, Guid? tenantId, HooshvareCatalogItemDto? hooshvare, ChatComposerCapabilitiesDto? capabilities)

    {

        var message = new HooshvareChatMessageDto { Role = "user", Content = text };

        if (fileIds.Count == 0) return message;

        var media = await ComposerMedia.ResolveAsync(fileIds, new SufiAIMediaResolutionContext

        {

            TenantId = tenantId, SessionId = sessionId, AllowOperatorGallery = false

        });

        foreach (var item in media)

        {

            var fileType = item.Kind switch
            {
                SufiAIMediaKind.Image => ChatAttachmentAllowedFileTypes.Image,
                SufiAIMediaKind.Pdf => ChatAttachmentAllowedFileTypes.Document,
                _ => ChatAttachmentAllowedFileTypes.Audio
            };

            if ((capabilities!.AllowedFileTypes & fileType) == 0)

                throw new BusinessException(SufiAIMediaErrorCodes.Unsupported);

            if (item.Kind == SufiAIMediaKind.Pdf)
                message.ContentParts.Add(new HooshvareChatContentPartDto
                {
                    Type = "file",
                    FileName = item.FileName,
                    MimeType = item.MimeType,
                    DataUrl = $"data:{item.MimeType};base64,{Convert.ToBase64String(item.Bytes)}"
                });
            else if (item.Kind == SufiAIMediaKind.Image)

                message.ContentParts.Add(new HooshvareChatContentPartDto

                {

                    Type = "image", MimeType = item.MimeType,

                    DataUrl = $"data:{item.MimeType};base64,{Convert.ToBase64String(item.Bytes)}"

                });

            else if (item.Kind == SufiAIMediaKind.Audio)

            {

                var transcript = await ComposerAudio.TranscribeAsync(new SufiAITranscriptionRequest

                {

                    WorkspaceName = hooshvare!.WorkspaceName, AudioData = item.Bytes,

                    AudioFormat = item.MimeType.Split('/').Last().Split(';')[0]

                });

                if (string.IsNullOrWhiteSpace(transcript.Text))

                    throw new BusinessException(SufiAIMediaErrorCodes.TranscriptionFailed);

                message.Content += "\n" + transcript.Text;

            }

            else throw new BusinessException(SufiAIMediaErrorCodes.Unsupported);

        }

        if (message.ContentParts.Count > 0)

            message.ContentParts.Insert(0, new HooshvareChatContentPartDto { Type = "text", Text = message.Content });

        return message;

    }

}

