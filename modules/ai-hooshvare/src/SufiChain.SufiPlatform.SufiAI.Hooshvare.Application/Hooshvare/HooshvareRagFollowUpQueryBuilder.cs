using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public static class HooshvareRagFollowUpQueryBuilder
{
    public const int MaxHistoryUserTurns = 4;
    public const int MaxAnchorCount = 2;
    public const int MaxAnchorCharacters = 256;
    public const int MaxCurrentMessageCharacters = 2048;

    private static readonly string[] BackwardReferences =
    [
        "این پلتفرم", "این سکو", "این سیستم", "این سرویس", "این محصول", "این ابزار",
        "لایسنسش", "مجوزش", "قیمتش", "هزینه اش", "بیشتر توضیح", "ادامه بده",
        "this platform", "this product", "this system", "this service", "this tool",
        "its license", "its licence", "its pricing", "tell me more", "explain more",
        "هذه المنصة", "هذا النظام", "هذا المنتج", "هذه الخدمة", "وضح أكثر",
        "esta plataforma", "este sistema", "este producto", "este servicio", "su licencia",
        "explica más"
    ];

    private static readonly HashSet<string> SocialMessages = new(StringComparer.Ordinal)
    {
        "سلام", "درود", "ممنون", "ممنونم", "مرسی", "متشکرم", "تشکر", "باشه", "بله",
        "hello", "hi", "hey", "thanks", "thank you", "ok", "okay", "yes",
        "مرحبا", "شكرا", "شکرا", "شكرا لك", "شکرا لک", "السلام عليكم", "السلام علیکم",
        "hola", "gracias", "muchas gracias", "vale"
    };

    public static string? TryBuild(HooshvareRuntimeRequestDto input)
    {
        if (string.IsNullOrWhiteSpace(input.Message)
            || input.Message.Length > MaxCurrentMessageCharacters)
        {
            return null;
        }

        var normalizedMessage = Normalize(input.Message);
        var paddedMessage = " " + normalizedMessage + " ";
        if (!BackwardReferences.Any(reference =>
                paddedMessage.Contains(" " + Normalize(reference) + " ", StringComparison.Ordinal)))
        {
            return null;
        }

        var anchors = new List<string>();
        var seenAnchors = new HashSet<string>(StringComparer.Ordinal) { normalizedMessage };
        foreach (var message in input.ConversationHistory
                     .Where(message => string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase))
                     .Reverse()
                     .Take(MaxHistoryUserTurns))
        {
            if (string.IsNullOrWhiteSpace(message.Content))
            {
                continue;
            }

            var anchor = LimitAnchor(message.Content.Trim());
            var normalizedAnchor = Normalize(anchor);
            if (normalizedAnchor.Length == 0
                || SocialMessages.Contains(normalizedAnchor)
                || !seenAnchors.Add(normalizedAnchor))
            {
                continue;
            }

            anchors.Add(anchor);
            if (anchors.Count == MaxAnchorCount)
            {
                break;
            }
        }

        if (anchors.Count == 0)
        {
            return null;
        }

        anchors.Reverse();
        return input.Message + "\n\nPrevious user questions:\n" + string.Join("\n", anchors);
    }

    private static string Normalize(string text)
    {
        return Regex.Replace(
                text.Replace('ي', 'ی').Replace('ك', 'ک').ToLowerInvariant(),
                @"[^\p{L}\p{M}\p{N}]+",
                " ")
            .Trim();
    }

    private static string LimitAnchor(string text)
    {
        if (text.Length <= MaxAnchorCharacters)
        {
            return text;
        }

        var length = char.IsHighSurrogate(text[MaxAnchorCharacters - 1])
            ? MaxAnchorCharacters - 1
            : MaxAnchorCharacters;
        return text.Substring(0, length).TrimEnd();
    }
}
