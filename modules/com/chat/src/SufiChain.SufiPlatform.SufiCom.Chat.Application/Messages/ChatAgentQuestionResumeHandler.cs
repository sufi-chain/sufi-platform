using System.Globalization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// The answer on a question card resumes the paused Chat Agent run.
/// The follow-up is an ordinary assistant message. The agent does not render its own UI.
/// </summary>
public class ChatAgentQuestionResumeHandler :
    ILocalEventHandler<ChatQuestionCardAnsweredEvent>,
    ITransientDependency
{
    private readonly IChatAgentOrchestratorAppService _orchestrator;
    private readonly IRepository<AgentRun, Guid> _runs;
    private readonly IChatSessionRepository _sessionRepository;
    private readonly ChatMessageManager _messageManager;
    private readonly ChatApplicationMapper _mapper;
    private readonly IChatRealtimeNotifier _realtimeNotifier;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<ChatAgentQuestionResumeHandler> _logger;

    public ChatAgentQuestionResumeHandler(
        IChatAgentOrchestratorAppService orchestrator,
        IRepository<AgentRun, Guid> runs,
        IChatSessionRepository sessionRepository,
        ChatMessageManager messageManager,
        ChatApplicationMapper mapper,
        IChatRealtimeNotifier realtimeNotifier,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        ILogger<ChatAgentQuestionResumeHandler> logger)
    {
        _orchestrator = orchestrator;
        _runs = runs;
        _sessionRepository = sessionRepository;
        _messageManager = messageManager;
        _mapper = mapper;
        _realtimeNotifier = realtimeNotifier;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    public virtual async Task HandleEventAsync(ChatQuestionCardAnsweredEvent eventData)
    {
        if (!await IsChatAgentQuestionAsync(eventData.MessageId))
        {
            return;
        }

        var current = _unitOfWorkManager.Current;
        if (current != null)
        {
            current.OnCompleted(() => ResumeAsync(eventData));
            return;
        }

        await ResumeAsync(eventData);
    }

    /// <summary>
    /// Bot intake also stores a question card. Only a suspended Chat Agent run should resume.
    /// </summary>
    private async Task<bool> IsChatAgentQuestionAsync(Guid messageId)
    {
        var messageKey = messageId.ToString("D");
        var runs = await _runs.GetListAsync(
            run => run.PendingApprovalIdempotencyKey == messageKey,
            includeDetails: false);
        return runs.Any(run => run.Status == AgentRunStatus.Suspended);
    }

    private async Task ResumeAsync(ChatQuestionCardAnsweredEvent eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            var kind = InferKind(eventData.SelectedReplyValue, eventData.AnswerText);
            var resume = ChatBotQuestionEngine.Read(kind, eventData.SelectedReplyValue, eventData.AnswerText);
            var culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            var result = await _orchestrator.ContinueAsync(new ChatAgentContinueInput
            {
                MessageId = eventData.MessageId,
                Accepted = resume.Accepted,
                Declined = resume.Declined,
                AnswerText = resume.Text,
                Culture = string.IsNullOrWhiteSpace(culture)
                    ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                    : culture
            });

            if (result.QuestionPosted || string.IsNullOrWhiteSpace(result.AssistantBody))
            {
                return;
            }

            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            var session = await _sessionRepository.GetAsync(eventData.SessionId);
            var message = await _messageManager.SendAsync(
                session,
                result.AssistantBody,
                ChatMessageSenderKind.Assistant,
                senderUserId: null,
                isAuthorizedOperator: true);
            _logger.LogInformation(
                "Chat agent resumed. SessionId={SessionId} MessageId={MessageId} HooshvareKey={HooshvareKey}",
                eventData.SessionId,
                message.Id,
                result.HooshvareKey);
            await _realtimeNotifier.NotifyMessageSentAsync(_mapper.ToDto(message));
            await uow.CompleteAsync();
        }
    }

    private static ChatBotQuestionKind InferKind(string? selectedReplyValue, string? answerText)
    {
        if (string.Equals(selectedReplyValue, ChatBotQuestionEngine.YesValue, StringComparison.OrdinalIgnoreCase)
            || string.Equals(selectedReplyValue, ChatBotQuestionEngine.NoValue, StringComparison.OrdinalIgnoreCase))
        {
            return ChatBotQuestionKind.YesNo;
        }

        if (string.IsNullOrWhiteSpace(selectedReplyValue) && !string.IsNullOrWhiteSpace(answerText))
        {
            return ChatBotQuestionKind.FreeText;
        }

        return ChatBotQuestionKind.Choice;
    }
}
