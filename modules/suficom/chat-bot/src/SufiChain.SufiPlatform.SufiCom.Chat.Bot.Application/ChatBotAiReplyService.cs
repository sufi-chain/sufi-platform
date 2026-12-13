using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

/// <summary>
/// Optional model reply. Declines to the localized fallback when the feature, the guard, or the
/// host completion source is absent. It does not open its own model client.
/// </summary>
public class ChatBotAiReplyService : ChatBotAppService, IChatBotAiReplyService
{
    protected IBotSessionStateRepository SessionRepository { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }

    public ChatBotAiReplyService(
        IBotSessionStateRepository sessionRepository,
        IBotDefinitionRepository definitionRepository)
    {
        SessionRepository = sessionRepository;
        DefinitionRepository = definitionRepository;
    }

    public virtual async Task<ChatBotAiReply?> TryReplyAsync(
        Guid sessionStateId,
        string userText,
        CancellationToken cancellationToken = default)
    {
        if (!await FeatureChecker.IsEnabledAsync(ChatBotFeatures.AiReplies))
        {
            return Fallback();
        }

        var source = LazyServiceProvider.LazyGetService<IChatBotAiCompletionSource>();
        if (source == null)
        {
            return Fallback();
        }

        var session = await SessionRepository.GetAsync(sessionStateId);
        var definition = await DefinitionRepository.GetAsync(session.BotDefinitionId);
        var result = await source.CompleteAsync(new ChatBotAiCompletionRequest
        {
            ChatSessionId = session.ChatSessionId,
            BotDefinitionId = definition.Id,
            WorkspaceName = definition.AiWorkspaceName,
            PromptTemplateName = definition.PromptTemplateName,
            UserText = userText ?? string.Empty
        }, cancellationToken);

        if (result.Completed && !string.IsNullOrWhiteSpace(result.Text))
        {
            return new ChatBotAiReply
            {
                Text = result.Text.Trim(),
                FromModel = true
            };
        }

        return Fallback();
    }

    protected virtual ChatBotAiReply Fallback()
    {
        return new ChatBotAiReply
        {
            Text = L["Ai:Fallback"],
            FromModel = false
        };
    }
}
