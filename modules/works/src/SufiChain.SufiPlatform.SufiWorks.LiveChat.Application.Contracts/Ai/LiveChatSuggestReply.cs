using System.Text;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// HDL-24: operator Suggest reply fills the composer draft and never sends.
/// </summary>
public static class LiveChatSuggestReply
{
    public const int ResponseWaitSeconds = 45;

    public static string BuildPrompt(IEnumerable<ChatMessageDto> messages)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Suggest a reply the operator can send. Draft only. Do not send.");
        foreach (var message in messages)
        {
            if (string.IsNullOrWhiteSpace(message.Body))
            {
                continue;
            }

            var role = message.SenderKind == ChatMessageSenderKind.Visitor
                ? "Visitor"
                : message.SenderKind == ChatMessageSenderKind.Operator
                    ? "Operator"
                    : message.SenderKind.ToString();
            builder.Append(role);
            builder.Append(": ");
            builder.AppendLine(message.Body.Trim());
        }

        return builder.ToString().Trim();
    }
}
