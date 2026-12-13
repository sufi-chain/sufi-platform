using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public interface IChatInboxAssistantAccessChecker
{
    Task<bool> CanAccessAsync(Guid? assistantId);

    Task EnsureCanAccessAsync(Guid? assistantId);

    Task EnsureCanAccessAsync(ChatSession session);

    bool AppliesTo(CreateChatSessionInput input);

    bool AppliesTo(ChatSession session);
}
