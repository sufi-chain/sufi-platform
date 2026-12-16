using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// User-owned notes for the current chat agent. The model must call these tools to save or erase.
/// </summary>
public class ChatAgentMemoryAppService : SufiApplicationService
{
    public const string SavedMessage = "Saved. Tell the user only after this result.";

    public const string ForgottenMessage = "Forgotten. Tell the user only after this result.";

    public const string MissingMessage = "Nothing matched. Do not say it was forgotten.";

    private readonly IAgentMemoryAppService _memory;
    private readonly ICurrentUser _user;

    public ChatAgentMemoryAppService(IAgentMemoryAppService memory, ICurrentUser user)
    {
        _memory = memory;
        _user = user;
    }

    [SufiAiMcpTool(
        "memory.remember",
        "Stores a fact the signed-in person asked you to remember for this agent. Call this before saying it is saved.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task<string> RememberAsync(string fact)
    {
        var text = (fact ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidContextValue);
        }

        var subjectId = DeskSubjectId();
        var key = "user." + Slug(text);
        var existing = await _memory.RetrieveAsync(AgentMemorySubjectKinds.ChatAgent, subjectId, key);
        var hit = existing.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));
        if (hit == null)
        {
            await _memory.RecordFactAsync(new RecordAgentMemoryFactInput
            {
                SubjectKind = AgentMemorySubjectKinds.ChatAgent,
                SubjectId = subjectId,
                Key = key,
                Value = text,
                Provenance = "user",
                Confidence = 1
            });
        }
        else
        {
            await _memory.UpdateFactAsync(hit.Id, text);
        }

        return SavedMessage;
    }

    [SufiAiMcpTool(
        "memory.forget",
        "Erases a fact this agent stored for the signed-in person. Call this before saying it is forgotten.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task<string> ForgetAsync(string fact)
    {
        var match = (fact ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(match))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidContextValue);
        }

        var hits = await _memory.RetrieveAsync(AgentMemorySubjectKinds.ChatAgent, DeskSubjectId(), exactKey: null);
        var removed = 0;
        foreach (var hit in hits)
        {
            if ((hit.Key != null && hit.Key.Contains(match, StringComparison.OrdinalIgnoreCase))
                || hit.Text.Contains(match, StringComparison.OrdinalIgnoreCase))
            {
                await _memory.ForgetFactAsync(hit.Id);
                removed++;
            }
        }

        return removed == 0 ? MissingMessage : ForgottenMessage;
    }

    private string DeskSubjectId()
    {
        if (_user.Id is not Guid userId)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope);
        }

        var agentKey = string.IsNullOrWhiteSpace(HooshvareToolSession.AgentKey)
            ? "home"
            : HooshvareToolSession.AgentKey.Trim();
        return AgentMemorySubjectKinds.DeskSubjectId(userId, agentKey);
    }

    private static string Slug(string text)
    {
        var chars = text.Where(char.IsLetterOrDigit).Take(40).ToArray();
        return chars.Length == 0 ? Guid.NewGuid().ToString("N")[..12] : new string(chars).ToLowerInvariant();
    }
}
