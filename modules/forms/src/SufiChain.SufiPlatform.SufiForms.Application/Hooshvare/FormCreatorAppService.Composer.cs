using System.Text.Json;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Integration;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using Volo.Abp;

using Volo.Abp.Authorization;



namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;



public partial class FormCreatorAppService

{

    protected virtual IChatIntegrationService ComposerChat => LazyServiceProvider.LazyGetRequiredService<IChatIntegrationService>();

    protected virtual IHooshvareCatalogAppService ComposerCatalog => LazyServiceProvider.LazyGetRequiredService<IHooshvareCatalogAppService>();

    protected virtual IChatComposerCapabilitiesAppService ComposerCapabilities => LazyServiceProvider.LazyGetRequiredService<IChatComposerCapabilitiesAppService>();

    protected virtual ISufiAIMediaResolver ComposerMedia => LazyServiceProvider.LazyGetRequiredService<ISufiAIMediaResolver>();

    protected virtual ISufiAIAudioService ComposerAudio => LazyServiceProvider.LazyGetRequiredService<ISufiAIAudioService>();



    public virtual async Task<Guid> CreateComposerSessionAsync()

    {

        await CheckOperationAsync(null);

        EnsureHooshvareAvailable();

        var hooshvare = await ComposerCatalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator);

        var session = await ComposerChat.CreateSessionAsync(new CreateChatSessionInput

        {

            Title = hooshvare.DisplayName,

            AccessMode = AccessMode.Internal,

            ConversationKind = ConversationKind.Assistant,

            ChannelOrigin = ChannelOrigin.Web,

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

    public virtual async Task<List<FormCreatorMessageDto>> GetComposerTranscriptAsync(Guid sessionId)

    {

        await CheckOperationAsync(null);

        var page = await ComposerChat.GetOwnedMessagesAsync(new GetChatMessageListInput

        {

            SessionId = sessionId,

            MaxResultCount = 100,

            Sorting = "CreationTime"

        });

        return page.Items

            .Where(message => !string.IsNullOrWhiteSpace(message.Body))

            .Select(message => new FormCreatorMessageDto

            {

                IsAssistant = message.SenderKind == ChatMessageSenderKind.Assistant,

                Content = message.Body,

                AttachmentFileIds = message.AttachmentFileIds ?? new List<Guid>()

            })

            .ToList();

    }

    protected virtual async Task RememberTurnAsync(FormCreatorConversationInput input, FormCreatorReplyDto reply)

    {

        if (input.SessionId is not Guid sessionId || sessionId == Guid.Empty)

            return;

        try

        {

            if (!string.IsNullOrWhiteSpace(input.Message))

                await ComposerChat.PostOwnedUserMessageAsync(new PostOwnedMessageInput

                {

                    SessionId = sessionId,

                    Body = input.Message

                });

            if (!string.IsNullOrWhiteSpace(reply.Message))

                await ComposerChat.PostOwnedAssistantMessageAsync(new PostOwnedMessageInput

                {

                    SessionId = sessionId,

                    Body = reply.Message

                });

        }

        catch (Exception exception) when (exception is not OperationCanceledException)

        {

            Logger.LogWarning(exception, "Form Creator could not store the conversation turn for session {SessionId}.", sessionId);

        }

    }



    private async Task<HooshvareRuntimeRequestDto> PrepareConversationAsync(FormCreatorConversationInput input, Guid hooshvareId)

    {

        var hasAttachments = input.AttachmentFileIds.Count > 0 || input.History.Any(m => m.AttachmentFileIds.Count > 0);

        HooshvareCatalogItemDto? hooshvare = null;

        Guid? tenantId = null;

        ChatComposerCapabilitiesDto? capabilities = null;

        if (input.SessionId.HasValue)

        {

            var session = await ComposerChat.GetOwnedSessionAsync(input.SessionId.Value);

            tenantId = session.TenantId;

            if (session.AssistantId != hooshvareId || !session.IsExternallyOrchestrated ||

                session.ConversationKind != ConversationKind.Assistant || session.Status == ChatSessionStatus.Closed)

                throw new AbpAuthorizationException();

        }

        else if (hasAttachments)

        {

            throw new BusinessException(SufiAIMediaErrorCodes.Unauthorized);

        }



        if (hasAttachments)

        {

            hooshvare = await ComposerCatalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator);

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

                    Content = JsonSerializer.Serialize(new { message = message.Content, proposal = (string?)null })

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

