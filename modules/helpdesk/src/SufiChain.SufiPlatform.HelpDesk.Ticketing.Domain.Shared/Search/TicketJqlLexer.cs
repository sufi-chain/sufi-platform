namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public static class TicketJqlLexer
{
    private static readonly Dictionary<string, TicketJqlTokenKind> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AND"] = TicketJqlTokenKind.And,
        ["OR"] = TicketJqlTokenKind.Or,
        ["NOT"] = TicketJqlTokenKind.Not,
        ["IN"] = TicketJqlTokenKind.In,
        ["IS"] = TicketJqlTokenKind.Is,
        ["EMPTY"] = TicketJqlTokenKind.Empty,
        ["ORDER"] = TicketJqlTokenKind.Order,
        ["BY"] = TicketJqlTokenKind.By,
        ["ASC"] = TicketJqlTokenKind.Asc,
        ["DESC"] = TicketJqlTokenKind.Desc
    };

    public static List<TicketJqlToken> Tokenize(string text, ICollection<TicketJqlDiagnostic> errors)
    {
        var tokens = new List<TicketJqlToken>();
        var index = 0;
        while (index < text.Length)
        {
            var current = text[index];
            if (char.IsWhiteSpace(current))
            {
                index++;
                continue;
            }

            if (current is '"' or '\'')
            {
                var token = ReadString(text, ref index, errors);
                if (token == null)
                {
                    break;
                }

                tokens.Add(token);
                continue;
            }

            if (TryOperator(text, ref index, out var op))
            {
                tokens.Add(op);
                continue;
            }

            if (char.IsDigit(current))
            {
                tokens.Add(ReadNumber(text, ref index));
                continue;
            }

            if (IsIdentifierStart(current))
            {
                tokens.Add(ReadIdentifier(text, ref index));
                continue;
            }

            errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnexpectedToken, index + 1, current.ToString()));
            break;
        }

        tokens.Add(new TicketJqlToken(TicketJqlTokenKind.End, string.Empty, text.Length));
        return tokens;
    }

    private static TicketJqlToken? ReadString(string text, ref int index, ICollection<TicketJqlDiagnostic> errors)
    {
        var start = index;
        var quote = text[index];
        index++;
        var buffer = new System.Text.StringBuilder();
        while (index < text.Length)
        {
            var current = text[index];
            if (current == quote)
            {
                index++;
                return new TicketJqlToken(TicketJqlTokenKind.String, buffer.ToString(), start);
            }

            if (current == '\\' && index + 1 < text.Length)
            {
                index++;
                buffer.Append(text[index] switch
                {
                    'n' => '\n',
                    't' => '\t',
                    _ => text[index]
                });
                index++;
                continue;
            }

            buffer.Append(current);
            index++;
        }

        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnterminatedString, start + 1, start + 1));
        return null;
    }

    private static bool TryOperator(string text, ref int index, out TicketJqlToken token)
    {
        var start = index;
        if (index + 1 < text.Length)
        {
            var pair = text.Substring(index, 2);
            var kind = pair switch
            {
                "!=" => TicketJqlTokenKind.NotEqual,
                ">=" => TicketJqlTokenKind.GreaterThanOrEqual,
                "<=" => TicketJqlTokenKind.LessThanOrEqual,
                _ => (TicketJqlTokenKind?)null
            };
            if (kind.HasValue)
            {
                index += 2;
                token = new TicketJqlToken(kind.Value, pair, start);
                return true;
            }
        }

        var single = text[index] switch
        {
            '=' => TicketJqlTokenKind.Equal,
            '~' => TicketJqlTokenKind.Contains,
            '>' => TicketJqlTokenKind.GreaterThan,
            '<' => TicketJqlTokenKind.LessThan,
            '(' => TicketJqlTokenKind.LeftParen,
            ')' => TicketJqlTokenKind.RightParen,
            ',' => TicketJqlTokenKind.Comma,
            _ => (TicketJqlTokenKind?)null
        };
        if (!single.HasValue)
        {
            token = null!;
            return false;
        }

        index++;
        token = new TicketJqlToken(single.Value, text[start].ToString(), start);
        return true;
    }

    private static TicketJqlToken ReadNumber(string text, ref int index)
    {
        var start = index;
        while (index < text.Length && char.IsDigit(text[index]))
        {
            index++;
        }

        if (index + 1 < text.Length && text[index] == '.' && char.IsDigit(text[index + 1]))
        {
            index++;
            while (index < text.Length && char.IsDigit(text[index]))
            {
                index++;
            }
        }

        if (index < text.Length && IsDurationUnit(text[index]) && TryReadDuration(text, start, out var end))
        {
            index = end;
        }

        return new TicketJqlToken(TicketJqlTokenKind.Number, text[start..index], start);
    }

    private static bool TryReadDuration(string text, int start, out int end)
    {
        var index = start;
        var sawUnit = false;
        while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.'))
        {
            var numberStart = index;
            if (text[index] == '.')
            {
                end = start;
                return false;
            }

            while (index < text.Length && char.IsDigit(text[index]))
            {
                index++;
            }

            if (index + 1 < text.Length && text[index] == '.' && char.IsDigit(text[index + 1]))
            {
                index++;
                while (index < text.Length && char.IsDigit(text[index]))
                {
                    index++;
                }
            }

            if (index == numberStart || index >= text.Length || !IsDurationUnit(text[index]))
            {
                end = start;
                return false;
            }

            sawUnit = true;
            index++;
        }

        end = index;
        return sawUnit;
    }

    private static bool IsDurationUnit(char value) => value is 'w' or 'd' or 'h' or 'm' or 'W' or 'D' or 'H' or 'M';

    private static TicketJqlToken ReadIdentifier(string text, ref int index)
    {
        var start = index;
        index++;
        while (index < text.Length && (IsIdentifierPart(text[index]) || text[index] == '.' || IsKeyHyphen(text, index)))
        {
            index++;
        }

        var raw = text[start..index];
        if (!raw.Contains('.') && Keywords.TryGetValue(raw, out var kind))
        {
            return new TicketJqlToken(kind, raw, start);
        }

        return new TicketJqlToken(TicketJqlTokenKind.Identifier, raw, start);
    }

    private static bool IsKeyHyphen(string text, int index) =>
        text[index] == '-' && index + 1 < text.Length && char.IsLetterOrDigit(text[index + 1]);

    private static bool IsIdentifierStart(char value) => value == '_' || char.IsLetter(value);

    private static bool IsIdentifierPart(char value) => value == '_' || char.IsLetterOrDigit(value);
}
