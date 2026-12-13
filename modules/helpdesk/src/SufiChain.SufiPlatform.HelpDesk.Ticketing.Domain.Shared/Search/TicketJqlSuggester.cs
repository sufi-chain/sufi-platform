using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public static class TicketJqlSuggester
{
    public static IReadOnlyList<TicketJqlSuggestion> Suggest(
        string? text,
        int caret,
        IReadOnlyCollection<string>? statusNames = null,
        IReadOnlyCollection<string>? issueTypeNames = null,
        IReadOnlyCollection<string>? sprintNames = null,
        IReadOnlyCollection<string>? linkTypeNames = null)
    {
        text ??= string.Empty;
        if (caret < 0)
        {
            caret = 0;
        }

        if (caret > text.Length)
        {
            caret = text.Length;
        }

        if (InsideString(text, caret))
        {
            return [];
        }

        var prefix = text[..caret];
        var errors = new List<TicketJqlDiagnostic>();
        var tokens = TicketJqlLexer.Tokenize(prefix, errors).Where(token => token.Kind != TicketJqlTokenKind.End).ToList();
        var boundary = caret == 0 || char.IsWhiteSpace(text[caret - 1]);
        TicketJqlToken? partial = null;
        if (!boundary && tokens.Count > 0)
        {
            partial = tokens[^1];
            tokens.RemoveAt(tokens.Count - 1);
        }

        var replaceFrom = partial?.Position ?? caret;
        var replaceTo = caret;
        var typed = partial?.Text ?? string.Empty;
        var previous = tokens.Count == 0 ? null : tokens[^1];
        var beforePrevious = tokens.Count < 2 ? null : tokens[^2];
        var inOrder = tokens.Any(token => token.Kind == TicketJqlTokenKind.Order);

        IReadOnlyList<TicketJqlSuggestion> suggestions;
        if (partial?.Kind is TicketJqlTokenKind.Equal or TicketJqlTokenKind.NotEqual or TicketJqlTokenKind.Contains
            or TicketJqlTokenKind.GreaterThan or TicketJqlTokenKind.GreaterThanOrEqual
            or TicketJqlTokenKind.LessThan or TicketJqlTokenKind.LessThanOrEqual)
        {
            suggestions = ValueSuggestions(FieldBefore(tokens, tokens.Count), statusNames, issueTypeNames, sprintNames, linkTypeNames);
        }
        else if (inOrder && (previous == null || previous.Kind is TicketJqlTokenKind.Order or TicketJqlTokenKind.By or TicketJqlTokenKind.Comma))
        {
            suggestions = FieldSuggestions(typed);
        }
        else if (inOrder && previous?.Kind == TicketJqlTokenKind.Identifier)
        {
            suggestions = KeywordSuggestions(typed, "ASC ", "DESC ");
        }
        else if (previous?.Kind == TicketJqlTokenKind.Is)
        {
            suggestions = KeywordSuggestions(typed, "EMPTY", "NOT EMPTY");
        }
        else if (previous?.Kind == TicketJqlTokenKind.Not && beforePrevious?.Kind == TicketJqlTokenKind.Is)
        {
            suggestions = KeywordSuggestions(typed, "EMPTY");
        }
        else if (previous?.Kind == TicketJqlTokenKind.Not && beforePrevious?.Kind == TicketJqlTokenKind.Identifier)
        {
            suggestions = KeywordSuggestions(typed, "IN (");
        }
        else if (IsValuePosition(previous, beforePrevious))
        {
            suggestions = ValueSuggestions(FieldBeforeOperator(tokens), statusNames, issueTypeNames, sprintNames, linkTypeNames)
                .Where(item => Starts(item.Insert.Trim().Trim('"'), typed.Trim('"')))
                .ToList();
        }
        else if (previous?.Kind == TicketJqlTokenKind.Identifier && !inOrder && IsFieldPosition(beforePrevious))
        {
            suggestions = OperatorSuggestions(previous.Text, typed);
        }
        else
        {
            suggestions = FieldSuggestions(typed);
            if (previous == null || previous.Kind is TicketJqlTokenKind.And or TicketJqlTokenKind.Or or TicketJqlTokenKind.LeftParen)
            {
                suggestions = suggestions.Concat(KeywordSuggestions(typed, "NOT ")).ToList();
            }
            else if (previous.Kind is TicketJqlTokenKind.RightParen or TicketJqlTokenKind.String or TicketJqlTokenKind.Number
                     or TicketJqlTokenKind.Empty or TicketJqlTokenKind.Asc or TicketJqlTokenKind.Desc
                     or TicketJqlTokenKind.Identifier)
            {
                suggestions = KeywordSuggestions(typed, "AND ", "OR ", "ORDER BY ");
            }
        }

        return suggestions
            .Select(item => new TicketJqlSuggestion(item.Insert, replaceFrom, replaceTo, item.Kind))
            .Where(item => item.Insert.Length > 0)
            .Take(40)
            .ToList();
    }

    private static bool IsFieldPosition(TicketJqlToken? before) =>
        before == null || before.Kind is TicketJqlTokenKind.And or TicketJqlTokenKind.Or or TicketJqlTokenKind.Not
            or TicketJqlTokenKind.LeftParen or TicketJqlTokenKind.Order or TicketJqlTokenKind.By;

    private static bool IsValuePosition(TicketJqlToken? previous, TicketJqlToken? beforePrevious)
    {
        if (previous == null)
        {
            return false;
        }

        if (previous.Kind is TicketJqlTokenKind.Equal or TicketJqlTokenKind.NotEqual or TicketJqlTokenKind.Contains
            or TicketJqlTokenKind.GreaterThan or TicketJqlTokenKind.GreaterThanOrEqual
            or TicketJqlTokenKind.LessThan or TicketJqlTokenKind.LessThanOrEqual)
        {
            return true;
        }

        if (previous.Kind == TicketJqlTokenKind.LeftParen && beforePrevious?.Kind is TicketJqlTokenKind.In)
        {
            return true;
        }

        return previous.Kind == TicketJqlTokenKind.Comma && !TokensLookLikeOrder(beforePrevious);
    }

    private static bool TokensLookLikeOrder(TicketJqlToken? token) =>
        token?.Kind is TicketJqlTokenKind.Asc or TicketJqlTokenKind.Desc or TicketJqlTokenKind.Identifier;

    private static string? FieldBeforeOperator(List<TicketJqlToken> tokens)
    {
        for (var i = tokens.Count - 1; i >= 0; i--)
        {
            if (tokens[i].Kind == TicketJqlTokenKind.Identifier)
            {
                return tokens[i].Text;
            }
        }

        return null;
    }

    private static string? FieldBefore(List<TicketJqlToken> tokens, int before)
    {
        for (var i = before - 1; i >= 0; i--)
        {
            if (tokens[i].Kind == TicketJqlTokenKind.Identifier)
            {
                return tokens[i].Text;
            }
        }

        return null;
    }

    private static IReadOnlyList<TicketJqlSuggestion> FieldSuggestions(string typed)
    {
        var list = new List<TicketJqlSuggestion>();
        foreach (var field in TicketJqlFieldCatalog.All)
        {
            if (Starts(field.Name, typed) || field.Aliases.Any(alias => Starts(alias, typed)))
            {
                list.Add(new TicketJqlSuggestion(field.Name + " ", 0, 0, "field"));
            }
        }

        if (Starts("cf.", typed) || typed.StartsWith("cf.", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new TicketJqlSuggestion("cf.", 0, 0, "field"));
        }

        return list;
    }

    private static IReadOnlyList<TicketJqlSuggestion> OperatorSuggestions(string fieldName, string typed)
    {
        var field = TicketJqlFieldCatalog.Find(fieldName);
        var operators = new List<string>();
        void Add(TicketJqlOperator op, string text)
        {
            if (field == null || field.Allows(op))
            {
                operators.Add(text);
            }
        }

        Add(TicketJqlOperator.Equal, "= ");
        Add(TicketJqlOperator.NotEqual, "!= ");
        Add(TicketJqlOperator.Contains, "~ ");
        Add(TicketJqlOperator.GreaterThan, "> ");
        Add(TicketJqlOperator.GreaterThanOrEqual, ">= ");
        Add(TicketJqlOperator.LessThan, "< ");
        Add(TicketJqlOperator.LessThanOrEqual, "<= ");
        Add(TicketJqlOperator.In, "IN (");
        Add(TicketJqlOperator.IsEmpty, "IS EMPTY ");
        Add(TicketJqlOperator.IsNotEmpty, "IS NOT EMPTY ");
        return KeywordSuggestions(typed, operators.ToArray());
    }

    private static IReadOnlyList<TicketJqlSuggestion> ValueSuggestions(
        string? fieldName,
        IReadOnlyCollection<string>? statusNames,
        IReadOnlyCollection<string>? issueTypeNames,
        IReadOnlyCollection<string>? sprintNames,
        IReadOnlyCollection<string>? linkTypeNames)
    {
        var field = TicketJqlFieldCatalog.Find(fieldName ?? string.Empty);
        var values = new List<string>();
        if (field == null)
        {
            values.Add("currentUser()");
            values.Add("now()");
        }
        else
        {
            switch (field.Domain)
            {
                case TicketJqlValueDomain.Priority:
                    values.AddRange(Enum.GetNames(typeof(TicketPriority)));
                    break;
                case TicketJqlValueDomain.Sla:
                    values.AddRange(Enum.GetNames(typeof(TicketSlaStatus)));
                    break;
                case TicketJqlValueDomain.Channel:
                    values.AddRange(Enum.GetNames(typeof(TicketChannelOrigin)));
                    break;
                case TicketJqlValueDomain.Status:
                    if (statusNames != null)
                    {
                        values.AddRange(statusNames.Where(name => !string.IsNullOrWhiteSpace(name)));
                    }

                    break;
                case TicketJqlValueDomain.IssueType:
                    if (issueTypeNames != null)
                    {
                        values.AddRange(issueTypeNames.Where(name => !string.IsNullOrWhiteSpace(name)));
                    }

                    break;
                case TicketJqlValueDomain.DateTime:
                    values.Add("now()");
                    break;
                case TicketJqlValueDomain.Guid when field.Name is "assignee" or "requester":
                    values.Add("currentUser()");
                    break;
                case TicketJqlValueDomain.LinkType:
                    if (linkTypeNames != null)
                    {
                        values.AddRange(linkTypeNames.Where(name => !string.IsNullOrWhiteSpace(name)).Select(Quote));
                    }

                    break;
                case TicketJqlValueDomain.Guid when field.Name == "sprint":
                    values.Add("openSprints()");
                    values.Add("closedSprints()");
                    if (sprintNames != null)
                    {
                        values.AddRange(sprintNames.Where(name => !string.IsNullOrWhiteSpace(name)));
                    }

                    break;
            }
        }

        return values.Select(value => new TicketJqlSuggestion(value.EndsWith(')') ? value + " " : value + " ", 0, 0, "value")).ToList();
    }

    private static string Quote(string name) =>
        name.Any(char.IsWhiteSpace) ? "\"" + name.Replace("\"", "\\\"") + "\"" : name;

    private static IReadOnlyList<TicketJqlSuggestion> KeywordSuggestions(string typed, params string[] words)
    {
        return words
            .Where(word => Starts(word.Trim(), typed) || Starts(word, typed))
            .Select(word => new TicketJqlSuggestion(word, 0, 0, "keyword"))
            .ToList();
    }

    private static bool Starts(string text, string typed) =>
        typed.Length == 0 || text.StartsWith(typed, StringComparison.OrdinalIgnoreCase);

    private static bool InsideString(string text, int caret)
    {
        var quote = '\0';
        for (var i = 0; i < caret && i < text.Length; i++)
        {
            var current = text[i];
            if (quote == '\0' && current is '"' or '\'')
            {
                quote = current;
                continue;
            }

            if (quote != '\0' && current == '\\')
            {
                i++;
                continue;
            }

            if (quote != '\0' && current == quote)
            {
                quote = '\0';
            }
        }

        return quote != '\0';
    }
}
