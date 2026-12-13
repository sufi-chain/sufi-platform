namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class NullChatBotAiReplyService : ChatBotAppService, IChatBotAiReplyService
{
    public virtual Task<ChatBotAiReply?> TryReplyAsync(
        Guid sessionStateId,
        string userText,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ChatBotAiReply?>(new ChatBotAiReply
        {
            Text = L["Ai:Fallback"],
            FromModel = false
        });
    }
}
