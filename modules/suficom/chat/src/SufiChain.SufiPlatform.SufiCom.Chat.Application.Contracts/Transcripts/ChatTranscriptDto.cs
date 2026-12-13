using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;

public class ChatTranscriptDto
{
    public ChatSessionDto Session { get; set; } = default!;

    public List<ChatMessageDto> Messages { get; set; } = new();

    public List<ConversationLinkDto> Links { get; set; } = new();

    public DateTime ExportedAt { get; set; }
}

public class ChatTranscriptExportOptions
{
    public bool IncludeInternalMessages { get; set; }

    public bool IncludeMetadata { get; set; }

    public bool IncludeLinks { get; set; } = true;

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }
}
