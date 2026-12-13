using System.Collections.Generic;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Stores an assistant reply for the current user when they participate in the session
/// or hold inbox reply. This is not an application service, so it has no HTTP endpoint.
/// </summary>
public interface IChatAssistantTranscriptWriter
{
    Task<List<ChatMessageDto>> SaveForCurrentUserAsync(SendAssistantTranscriptInput input);
}
