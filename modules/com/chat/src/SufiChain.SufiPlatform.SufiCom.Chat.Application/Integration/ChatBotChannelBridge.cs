using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Server-side chat writes for a bot. Checks the usage guard, then posts as an
/// authorized operator so an anonymous visitor is not granted inbox permissions.
/// </summary>
public class ChatBotChannelBridge : SufiApplicationService, IChatBotChannelBridge
{
    public const string LinkedEntityType = "ChatBot";

    protected IChatSessionRepository SessionRepository { get; }
    protected IChatMessageRepository MessageRepository { get; }
    protected IChatQuestionCardRepository QuestionCardRepository { get; }
    protected IConversationLinkRepository LinkRepository { get; }
    protected ConversationLinkManager LinkManager { get; }
    protected ChatMessageManager MessageManager { get; }
    protected ChatSessionManager SessionManager { get; }
    protected IChatUsageGuard UsageGuard { get; }
    protected ChatApplicationMapper Mapper { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }

    public ChatBotChannelBridge(
        IChatSessionRepository sessionRepository,
        IChatMessageRepository messageRepository,
        IChatQuestionCardRepository questionCardRepository,
        IConversationLinkRepository linkRepository,
        ConversationLinkManager linkManager,
        ChatMessageManager messageManager,
        ChatSessionManager sessionManager,
        IChatUsageGuard usageGuard,
        ChatApplicationMapper mapper,
        IChatRealtimeNotifier realtimeNotifier)
    {
        SessionRepository = sessionRepository;
        MessageRepository = messageRepository;
        QuestionCardRepository = questionCardRepository;
        LinkRepository = linkRepository;
        LinkManager = linkManager;
        MessageManager = messageManager;
        SessionManager = sessionManager;
        UsageGuard = usageGuard;
        Mapper = mapper;
        RealtimeNotifier = realtimeNotifier;
    }

    public virtual async Task LinkChatBotAsync(Guid sessionId, Guid botDefinitionId, string questionMode, Guid? formDefinitionId)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        var botId = botDefinitionId.ToString("D");
        var existing = await LinkRepository.GetListBySessionAsync(sessionId);
        if (existing.Any(link =>
                string.Equals(link.LinkedEntityType, LinkedEntityType, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(link.LinkedEntityId, botId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var extra = new Volo.Abp.Data.ExtraPropertyDictionary
        {
            ["questionMode"] = questionMode,
            ["formDefinitionId"] = formDefinitionId?.ToString("D")
        };
        await LinkManager.CreateAsync(session, LinkedEntityType, botDefinitionId, "runtime", extra);
    }

    public virtual async Task<ChatBotLinkContext?> FindChatBotLinkAsync(Guid sessionId)
    {
        var links = await LinkRepository.GetListBySessionAsync(sessionId);
        var link = links.FirstOrDefault(item =>
            string.Equals(item.LinkedEntityType, LinkedEntityType, StringComparison.OrdinalIgnoreCase));
        if (link == null || !Guid.TryParse(link.LinkedEntityId, out var botId))
        {
            return null;
        }

        Guid? formId = null;
        if (link.ExtraProperties.TryGetValue("formDefinitionId", out var raw) &&
            Guid.TryParse(raw?.ToString(), out var parsed) &&
            parsed != Guid.Empty)
        {
            formId = parsed;
        }

        var mode = link.ExtraProperties.TryGetValue("questionMode", out var modeValue)
            ? modeValue?.ToString() ?? QuestionRunModeName.ScriptedFlow
            : QuestionRunModeName.ScriptedFlow;
        return new ChatBotLinkContext
        {
            BotDefinitionId = botId,
            QuestionMode = mode,
            FormDefinitionId = formId
        };
    }

    public virtual async Task<Guid> PostQuestionCardAsync(PostQuestionCardInput input)
    {
        var session = await SessionRepository.GetAsync(input.SessionId);
        await EnsureCanSendAsync(session, ChatMessageSenderKind.Assistant, null);
        var metadata = ChatMessageMetadata.CreateQuestionCard(new ChatMessageQuestionCardMetadata
        {
            AllowCustomAnswer = input.AllowCustomAnswer,
            Replies = input.Replies.Select(reply => new ChatMessageQuestionReplyMetadata
            {
                Value = reply.Value,
                Label = reply.Label
            }).ToList()
        });
        var message = await MessageManager.SendAsync(
            session,
            input.Question,
            ChatMessageSenderKind.Assistant,
            isAuthorizedOperator: true,
            metadata: metadata);
        var card = new ChatQuestionCard(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            message.Id,
            session.Id,
            input.Question,
            input.AllowCustomAnswer);
        var order = 0;
        foreach (var reply in input.Replies)
        {
            card.AddReply(new ChatQuestionCardReply(GuidGenerator.Create(), order++, reply.Value, reply.Label));
        }

        await QuestionCardRepository.InsertAsync(card, autoSave: true);
        await UsageGuard.RecordMessageSentAsync(session.Id, ChatMessageSenderKind.Assistant);
        await RealtimeNotifier.NotifyMessageSentAsync(Mapper.ToDto(message));
        return message.Id;
    }

    public virtual async Task RecordQuestionAnswerAsync(RecordQuestionAnswerInput input)
    {
        var card = await QuestionCardRepository.FindByMessageIdAsync(input.MessageId)
            ?? throw new BusinessException(ChatErrorCodes.MessageContentRequired);
        card.RecordAnswer(input.SelectedReplyValue, input.CustomText, Clock.Now);
        await QuestionCardRepository.UpdateAsync(card, autoSave: true);

        var message = await MessageRepository.GetAsync(input.MessageId);
        var metadata = message.GetMetadata() ?? ChatMessageMetadata.CreateQuestionCard();
        metadata.ContentKind = ChatMessageContentKind.QuestionCard;
        metadata.QuestionCard ??= new ChatMessageQuestionCardMetadata();
        metadata.QuestionCard.IsAnswered = true;
        metadata.QuestionCard.AllowCustomAnswer = card.AllowCustomAnswer;
        metadata.QuestionCard.SelectedReplyValue = card.SelectedReplyValue;
        metadata.QuestionCard.AnswerText = card.AnswerText;
        if (metadata.QuestionCard.Replies.Count == 0)
        {
            metadata.QuestionCard.Replies = card.Replies
                .OrderBy(reply => reply.SortOrder)
                .Select(reply => new ChatMessageQuestionReplyMetadata
                {
                    Value = reply.Value,
                    Label = reply.Label
                })
                .ToList();
        }

        message.SetMetadata(metadata);
        await MessageRepository.UpdateAsync(message, autoSave: true);

        var session = await SessionRepository.GetAsync(card.SessionId);
        var body = card.AnswerText ?? card.SelectedReplyValue ?? string.Empty;
        await EnsureCanSendAsync(session, ChatMessageSenderKind.Visitor, input.AnonymousVisitorId);
        var visitorMessage = await MessageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.Visitor,
            anonymousVisitorId: input.AnonymousVisitorId);
        await UsageGuard.RecordMessageSentAsync(session.Id, ChatMessageSenderKind.Visitor);
        await RealtimeNotifier.NotifyMessageSentAsync(Mapper.ToDto(message));
        await RealtimeNotifier.NotifyMessageSentAsync(Mapper.ToDto(visitorMessage));
    }

    public virtual async Task CloseSessionAsync(Guid sessionId)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        await SessionManager.CloseAsync(session, CurrentUser.Id);
    }

    public virtual async Task<Guid?> FindSessionIdByExternalThreadAsync(string connectorName, string externalThreadId)
    {
        var session = await SessionRepository.FindByConnectorExternalThreadAsync(
            CurrentTenant.Id,
            connectorName,
            externalThreadId);
        return session?.Id;
    }

    public virtual async Task SetConnectorThreadAsync(Guid sessionId, string connectorName, string externalThreadId)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        session.SetConnectorMetadata(new ChannelSessionConnectorMetadata
        {
            ConnectorName = connectorName,
            ExternalThreadId = externalThreadId
        });
        await SessionRepository.UpdateAsync(session, autoSave: true);
    }

    public virtual async Task<Guid> PostAssistantTextAsync(Guid sessionId, string body)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        await EnsureCanSendAsync(session, ChatMessageSenderKind.Assistant, null);
        var message = await MessageManager.SendAsync(
            session,
            body,
            ChatMessageSenderKind.Assistant,
            isAuthorizedOperator: true);
        await UsageGuard.RecordMessageSentAsync(session.Id, ChatMessageSenderKind.Assistant);
        await RealtimeNotifier.NotifyMessageSentAsync(Mapper.ToDto(message));
        return message.Id;
    }

    protected virtual async Task EnsureCanSendAsync(ChatSession session, ChatMessageSenderKind sender, string? anonymousVisitorId)
    {
        var result = await UsageGuard.CheckCanSendMessageAsync(new ChatSendMessageContext
        {
            TenantId = session.TenantId,
            SessionId = session.Id,
            UserId = CurrentUser.Id,
            AnonymousVisitorId = anonymousVisitorId,
            AccessMode = session.AccessMode,
            SenderKind = sender
        });
        if (!result.IsAllowed)
        {
            await RealtimeNotifier.NotifyUsageLimitExceededAsync(session.Id, Mapper.ToDto(result));
            throw new BusinessException(result.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
        }
    }
}
