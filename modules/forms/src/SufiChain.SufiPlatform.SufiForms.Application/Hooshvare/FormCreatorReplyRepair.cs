using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

/// <summary>
/// A Free Models Router turn often ends with finish reason "length" and a cut-off JSON envelope.
/// Keep the message and any proposal text that did arrive instead of failing the turn.
/// </summary>
public static class FormCreatorReplyRepair
{
    public const int MaxFieldLength = 32000;

    public static FormCreatorReplyDto? TryRepair(string? response)
    {
        var text = Unwrap(response);
        if (string.IsNullOrWhiteSpace(text) || !text.TrimStart().StartsWith('{'))
        {
            return null;
        }

        if (text.Split("\"message\"", StringSplitOptions.None).Length > 2)
        {
            return null;
        }

        if (ProposalIsNotText(text))
        {
            return null;
        }

        FormCreatorReplyDto? parsed = null;
        try
        {
            parsed = JsonSerializer.Deserialize<FormCreatorReplyDto>(
                text,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            parsed = null;
        }

        var message = parsed?.Message;
        var proposal = parsed?.Proposal;
        if (string.IsNullOrWhiteSpace(message))
        {
            message = ExtractString(text, "message");
            proposal = ExtractString(text, "proposal");
        }

        if (string.IsNullOrWhiteSpace(message) || message.Length > MaxFieldLength)
        {
            return null;
        }

        if (string.Equals(message.Trim(), "conversational reply", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (proposal != null && proposal.Length > MaxFieldLength)
        {
            proposal = proposal[..MaxFieldLength];
        }

        return new FormCreatorReplyDto
        {
            Message = message.Trim(),
            Proposal = string.IsNullOrWhiteSpace(proposal) ? null : proposal
        };
    }

    private static bool ProposalIsNotText(string text)
    {
        var marker = "\"proposal\"";
        var start = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return false;
        }

        var colon = text.IndexOf(':', start + marker.Length);
        if (colon < 0)
        {
            return false;
        }

        var cursor = colon + 1;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
        {
            cursor++;
        }

        if (cursor >= text.Length)
        {
            return false;
        }

        var next = text[cursor];
        return next is not '"' and not 'n';
    }

    private static string Unwrap(string? response)
    {
        var text = (response ?? string.Empty).Trim();
        if (!text.StartsWith("```", StringComparison.Ordinal))
        {
            return text;
        }

        var newline = text.IndexOf('\n');
        if (newline < 0)
        {
            return text;
        }

        var language = text.Substring(3, newline - 3).Trim();
        if (language.Length != 0 && !language.Equals("json", StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        text = text[(newline + 1)..].Trim();
        return text.EndsWith("```", StringComparison.Ordinal) ? text[..^3].Trim() : text;
    }

    private static string? ExtractString(string text, string property)
    {
        var marker = "\"" + property + "\"";
        var start = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return null;
        }

        var colon = text.IndexOf(':', start + marker.Length);
        if (colon < 0)
        {
            return null;
        }

        var cursor = colon + 1;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
        {
            cursor++;
        }

        if (cursor >= text.Length || text[cursor] != '"')
        {
            return null;
        }

        cursor++;
        var value = new System.Text.StringBuilder();
        while (cursor < text.Length)
        {
            var character = text[cursor++];
            if (character == '\\' && cursor < text.Length)
            {
                var escaped = text[cursor++];
                value.Append(escaped switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    _ => escaped
                });
                continue;
            }

            if (character == '"')
            {
                return value.ToString();
            }

            value.Append(character);
        }

        return value.Length == 0 ? null : value.ToString();
    }
}
