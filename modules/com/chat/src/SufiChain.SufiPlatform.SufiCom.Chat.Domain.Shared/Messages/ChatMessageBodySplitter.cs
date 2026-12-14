namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Splits a chat body into parts that fit <see cref="ChatConsts.MaxMessageBodyLength"/>.
/// A long assistant reply is stored as several messages so a reload still shows it.
/// </summary>
public static class ChatMessageBodySplitter
{
    public static IReadOnlyList<string> Split(string? body, int maxLength = ChatConsts.MaxMessageBodyLength)
    {
        if (string.IsNullOrEmpty(body))
        {
            return Array.Empty<string>();
        }

        if (maxLength < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLength));
        }

        if (body.Length <= maxLength)
        {
            return new[] { body };
        }

        var parts = new List<string>();
        var index = 0;
        while (index < body.Length)
        {
            var remaining = body.Length - index;
            var take = Math.Min(maxLength, remaining);
            if (take == maxLength && remaining > maxLength)
            {
                var windowEnd = index + take;
                var breakAt = body.LastIndexOf('\n', windowEnd - 1, take);
                if (breakAt < index + (maxLength / 2))
                {
                    breakAt = body.LastIndexOf(' ', windowEnd - 1, take);
                }

                if (breakAt >= index + (maxLength / 2))
                {
                    take = breakAt - index + 1;
                }
            }

            // Keep a surrogate pair in one part. The stored column is text, not bytes.
            if (take > 1 && index + take < body.Length && char.IsHighSurrogate(body[index + take - 1]))
            {
                take--;
            }

            if (take < 1)
            {
                take = Math.Min(maxLength, remaining);
            }

            parts.Add(body.Substring(index, take));
            index += take;
        }

        return parts;
    }
}
