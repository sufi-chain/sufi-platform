using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// User prompt, then confirmation card, then assistant reply when clocks match.
/// </summary>
public static class ChatTranscriptOrder
{
    public static int Compare(ChatMessageDto left, ChatMessageDto right)
    {
        var time = left.CreationTime.CompareTo(right.CreationTime);
        if (time != 0)
        {
            return time;
        }

        var rank = Rank(left).CompareTo(Rank(right));
        return rank != 0 ? rank : left.Id.CompareTo(right.Id);
    }

    private static int Rank(ChatMessageDto message)
    {
        if (message.QuestionCard != null)
        {
            return 1;
        }

        return message.SenderKind == ChatMessageSenderKind.Assistant ? 2 : 0;
    }
}
