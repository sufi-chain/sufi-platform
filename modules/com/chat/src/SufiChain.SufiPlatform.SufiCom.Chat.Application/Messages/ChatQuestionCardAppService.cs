using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Raises one QuestionCard message and stores the answer on the conversation.
/// ChatBot prepares the replies. This service does not render a question UI.
/// </summary>
[Authorize(ChatPermissions.Inbox.User)]
public class ChatQuestionCardAppService : ChatAppService, IChatQuestionCardAppService
{
    protected IChatQuestionCardRepository CardRepository { get; }
    protected IChatMessageRepository MessageRepository { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected ChatMessageManager MessageManager { get; }
    protected ChatApplicationMapper Mapper { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }
    protected IChatInboxAssistantAccessChecker AssistantAccessChecker { get; }

    public ChatQuestionCardAppService(
        IChatQuestionCardRepository cardRepository,
        IChatMessageRepository messageRepository,
        IChatSessionRepository sessionRepository,
        ChatMessageManager messageManager,
        ChatApplicationMapper mapper,
        IChatRealtimeNotifier realtimeNotifier,
        IChatInboxAssistantAccessChecker assistantAccessChecker)
    {
        CardRepository = cardRepository;
        MessageRepository = messageRepository;
        SessionRepository = sessionRepository;
        MessageManager = messageManager;
        Mapper = mapper;
        RealtimeNotifier = realtimeNotifier;
        AssistantAccessChecker = assistantAccessChecker;
    }

    [RemoteService(false)]
    public virtual async Task<ChatMessageDto> RaiseAsync(RaiseChatQuestionCardInput input)
    {
        var session = await SessionRepository.GetAsync(input.SessionId);
        await EnsureSessionAccessAsync(session);
        var draft = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ToEngineKind(input.Kind),
            Prompt = input.Prompt,
            Culture = string.IsNullOrWhiteSpace(input.Culture)
                ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                : input.Culture,
            AllowCustomAnswer = input.AllowCustomAnswer || input.Kind == ChatQuestionCardKind.FreeText,
            Options = (input.Replies ?? new List<ChatQuestionReplyInput>())
                .Select(reply => new ChatBotQuestionOption(reply.Value, reply.Label))
                .ToList()
        });

        var message = await MessageManager.SendAsync(
            session,
            draft.Prompt,
            ChatMessageSenderKind.Assistant,
            senderUserId: null,
            isAuthorizedOperator: true,
            metadata: ChatMessageMetadata.CreateQuestionCard());
        var card = new ChatQuestionCard(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            message.Id,
            session.Id,
            draft.Prompt,
            draft.AllowCustomAnswer);
        var sort = 0;
        foreach (var reply in draft.Replies)
        {
            card.AddReply(new ChatQuestionCardReply(GuidGenerator.Create(), sort++, reply.Value, reply.Label));
        }

        await CardRepository.InsertAsync(card, autoSave: true);
        var dto = Mapper.ToDto(message);
        dto.QuestionCard = ChatQuestionCardMapper.ToDto(card);
        await RealtimeNotifier.NotifyMessageSentAsync(dto);
        return dto;
    }

    public virtual async Task<ChatMessageDto> AnswerAsync(AnswerChatQuestionCardInput input)
    {
        var card = await CardRepository.FindByMessageIdAsync(input.MessageId);
        if (card == null)
        {
            throw new BusinessException(ChatErrorCodes.MessageNotFound)
                .WithData("MessageId", input.MessageId);
        }

        var session = await SessionRepository.GetAsync(card.SessionId);
        await EnsureSessionAccessAsync(session);
        if (card.AnsweredAt == null)
        {
            card.RecordAnswer(input.SelectedReplyValue, input.CustomText, Clock.Now);
            await CardRepository.UpdateAsync(card, autoSave: true);
        }

        var message = await MessageRepository.GetAsync(card.MessageId);
        var dto = Mapper.ToDto(message);
        dto.QuestionCard = ChatQuestionCardMapper.ToDto(card);
        return dto;
    }

    public virtual async Task<List<ChatQuestionCardDto>> GetBySessionAsync(Guid sessionId)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        await EnsureSessionAccessAsync(session);
        var cards = await CardRepository.GetListBySessionAsync(sessionId);
        return cards.Select(ChatQuestionCardMapper.ToDto).ToList();
    }

    private async Task EnsureSessionAccessAsync(ChatSession session)
    {
        await EnsureCanAccessSessionAsync(session);
        if (AssistantAccessChecker.AppliesTo(session))
        {
            await AssistantAccessChecker.EnsureCanAccessAsync(session);
        }
    }

    private static ChatBotQuestionKind ToEngineKind(ChatQuestionCardKind kind)
    {
        return kind switch
        {
            ChatQuestionCardKind.Choice => ChatBotQuestionKind.Choice,
            ChatQuestionCardKind.YesNo => ChatBotQuestionKind.YesNo,
            _ => ChatBotQuestionKind.FreeText
        };
    }
}
