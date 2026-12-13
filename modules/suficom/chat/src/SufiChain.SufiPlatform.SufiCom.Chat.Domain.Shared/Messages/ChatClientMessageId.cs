using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// One operator send keeps one client message id. A retry of that id is the same message.
/// </summary>
public static class ChatClientMessageId
{
    public static bool IsRepeat(IDictionary<string, object>? extras, Guid clientMessageId)
    {
        if (clientMessageId == Guid.Empty || extras == null)
        {
            return false;
        }

        return extras.TryGetValue(ChatMessageExtraPropertyKeys.ClientMessageId, out var stored)
            && string.Equals(stored?.ToString(), clientMessageId.ToString("D"), StringComparison.OrdinalIgnoreCase);
    }
}
