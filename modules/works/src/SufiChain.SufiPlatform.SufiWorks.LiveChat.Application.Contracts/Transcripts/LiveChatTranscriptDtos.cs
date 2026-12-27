using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Transcripts;

/// <summary>
/// LiveChat transcript view over a Chat session. Message content, the session snapshot,
/// and links are read from Chat (Chat is the system of record); LiveChat duplicates none.
/// </summary>
public class LiveChatTranscriptDto : EntityDto<Guid>
{
    public Guid ChatSessionId { get; set; }

    public ChatSessionDto? Session { get; set; }

    public List<ChatMessageDto> Messages { get; set; } = new();

    public List<ConversationLinkDto> Links { get; set; } = new();

    public DateTime ExportedAt { get; set; }
}

public class GetLiveChatTranscriptInput
{
    public Guid SessionProfileId { get; set; }
    public bool IncludeInternal { get; set; }
}
