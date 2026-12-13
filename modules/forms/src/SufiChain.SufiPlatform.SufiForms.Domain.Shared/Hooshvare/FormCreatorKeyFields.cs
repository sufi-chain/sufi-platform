namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

/// <summary>
/// The only facts Form Creator must know before it can write a proposal:
/// what the form is for, and which fields it collects. Everything else has a default.
/// </summary>
public static class FormCreatorKeyFields
{
    public const string Purpose = "purpose";

    public const string Fields = "fields";

    public const string ReviewInstruction =
        "Review instruction: write the complete Markdown proposal from the existing conversation. Do not ask a question. The purpose and the fields are already known. Use defaults for optional details such as audience, title, key, validation, indexing and layout.";

    public static IReadOnlyList<string> Missing(IEnumerable<string>? userMessages)
    {
        var text = string.Join("\n", userMessages ?? Array.Empty<string>()).Trim();
        var missing = new List<string>();
        if (!HasPurpose(text))
        {
            missing.Add(Purpose);
        }

        if (!HasFields(text))
        {
            missing.Add(Fields);
        }

        return missing;
    }

    public static string Draft(IEnumerable<string>? userMessages)
    {
        var text = string.Join(
            "\n\n",
            (userMessages ?? Array.Empty<string>()).Select(line => line.Trim()).Where(line => line.Length > 0));
        return "# Form proposal\n\n## Purpose\n"
            + text
            + "\n\n## Fields\nInclude every field named above, in that order. Use email for an email address, long text for a message, and short text otherwise. Each named field is required unless the conversation says it is optional.\n\n## Assumptions\nTitle and key are derived from the purpose. Indexing is off. Do not add a lookup or a file field unless the conversation asks for one.\n";
    }

    private static bool HasPurpose(string text) =>
        text.Length >= 20 && text.Any(char.IsLetter);

    private static bool HasFields(string text)
    {
        if (text.Length == 0)
        {
            return false;
        }

        var lower = text.ToLowerInvariant();
        if (lower.Contains("field", StringComparison.Ordinal)
            || text.Contains("فیلد", StringComparison.Ordinal)
            || text.Contains("حقل", StringComparison.Ordinal)
            || lower.Contains("campo", StringComparison.Ordinal))
        {
            return true;
        }

        var hints = new[]
        {
            "name", "email", "phone", "message", "address",
            "نام", "ایمیل", "تلفن", "پیام",
            "correo", "mensaje", "nombre",
            "بريد", "هاتف", "رسالة"
        };
        var hits = hints.Count(hint => lower.Contains(hint, StringComparison.Ordinal) || text.Contains(hint, StringComparison.Ordinal));
        if (hits >= 2)
        {
            return true;
        }

        var parts = text.Split(new[] { ',', '،', ';', '؛', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var named = 0;
        foreach (var part in parts)
        {
            var length = part.Trim().Length;
            if (length is >= 2 and <= 40)
            {
                named++;
            }
        }

        return named >= 3;
    }
}
