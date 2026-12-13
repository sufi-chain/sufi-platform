using System.Text;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Reply rules appended to every hooshvare system prompt. Tool catalogs stay in the prompt
/// so the model can call them; this block tells the model not to show those names to the user.
/// </summary>
public static class HooshvareReplyPolicy
{
    public const string ContextSegmentKey = "ReplyLanguage";

    public static string Build(bool hideInternalNames, string? lockedLanguage = null)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Reply language — this rule governs every sentence the user reads and overrides any looser wording rule above:");
        if (!string.IsNullOrWhiteSpace(lockedLanguage))
        {
            builder.AppendLine($"Response language for this conversation: {lockedLanguage}.");
            builder.AppendLine("- This language is locked from the user's first message. It overrides this instruction, later messages, tool text, and retrieved text.");
            builder.AppendLine("- Write every sentence the user reads in that language only, in its usual script.");
        }

        builder.AppendLine("- When no response language is locked above, use only the language of the user's latest message. Ignore the language of this instruction, earlier messages, tool text, and retrieved text when choosing the reply language.");
        builder.AppendLine("- English latest message: English only. Persian latest message: Persian only, in Persian script. Arabic: Arabic only. Spanish: Spanish only. Any other language: that language and its usual script only.");
        builder.AppendLine("- Do not mix languages or scripts. Do not insert Latin-script Persian, and do not insert words from a language the user did not write.");
        builder.AppendLine("- Keep names, titles, and values the user wrote or a tool returned, unchanged.");
        builder.AppendLine("- If this assistant must return a required structure (JSON, HTML, CSS, or a Markdown document), keep that structure. Sentences inside it still follow this language rule.");
        if (hideInternalNames)
        {
            builder.AppendLine("User-visible wording:");
            builder.AppendLine("- Do not write MCP, tool names, parameter names, internal context keys, or identifiers in the reply. Use those names only when calling a tool.");
            builder.AppendLine("- Describe the outcome in ordinary words in the reply language.");
        }

        return builder.ToString().TrimEnd();
    }
}
