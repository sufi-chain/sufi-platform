using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Inline button questions for the agent and for any hooshvare that is allowed to call this tool.
/// </summary>
public class ChatAgentAskAppService : SufiApplicationService
{
    private readonly IChatQuestionCardAppService _cards;

    public ChatAgentAskAppService(IChatQuestionCardAppService cards)
    {
        _cards = cards;
    }

    [SufiAiMcpTool(
        "chat.ask_with_buttons",
        "Asks the user one question inside the chat. Options are labels separated by |. Use the user's words. Never name a module. Stop after this tool.",
        Category = "Chat Agent",
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual async Task<string> AskAsync(string prompt, string options)
    {
        var sessionId = HooshvareToolSession.SessionId
            ?? throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope);
        var replies = (options ?? string.Empty)
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(label => new ChatQuestionReplyInput { Value = label, Label = label })
            .ToList();
        await _cards.RaiseAsync(new RaiseChatQuestionCardInput
        {
            SessionId = sessionId,
            Prompt = prompt,
            Kind = replies.Count == 0 ? ChatQuestionCardKind.FreeText : ChatQuestionCardKind.Choice,
            AllowCustomAnswer = replies.Count == 0,
            Replies = replies
        });
        return "The question is in the chat. Stop and wait for the button.";
    }
}
