namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public enum TicketJqlOperator
{
    Equal,
    NotEqual,
    Contains,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    In,
    NotIn,
    IsEmpty,
    IsNotEmpty
}

public enum TicketJqlValueKind
{
    Word,
    String,
    Number,
    Guid,
    DateTime,
    Enum,
    Function
}

public enum TicketJqlValueDomain
{
    String,
    Guid,
    Priority,
    Sla,
    Channel,
    DateTime,
    Status,
    IssueType,
    Number,
    Duration,
    LinkType
}

public enum TicketJqlTokenKind
{
    Identifier,
    String,
    Number,
    Equal,
    NotEqual,
    Contains,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    LeftParen,
    RightParen,
    Comma,
    And,
    Or,
    Not,
    In,
    Is,
    Empty,
    Order,
    By,
    Asc,
    Desc,
    End
}

public static class TicketJqlCodes
{
    public const string UnexpectedToken = "Ticketing:JqlUnexpectedToken";
    public const string UnterminatedString = "Ticketing:JqlUnterminatedString";
    public const string Expected = "Ticketing:JqlExpected";
    public const string UnknownFunction = "Ticketing:JqlUnknownFunction";
    public const string FunctionArgs = "Ticketing:JqlFunctionArgs";
    public const string TypeMismatch = "Ticketing:JqlTypeMismatch";
    public const string UnknownValue = "Ticketing:JqlUnknownValue";
    public const string UnknownStatus = "Ticketing:JqlUnknownStatus";
    public const string CurrentUserRequired = "Ticketing:JqlCurrentUserRequired";
    public const string CustomFieldIndexMissing = "Ticketing:JqlCustomFieldIndexMissing";
    public const string CustomFieldSort = "Ticketing:JqlCustomFieldSort";
    public const string EmptyIn = "Ticketing:JqlEmptyIn";
    public const string InvalidDate = "Ticketing:JqlInvalidDate";
    public const string InvalidGuid = "Ticketing:JqlInvalidGuid";
    public const string TooLong = "Ticketing:JqlTooLong";
}

public sealed class TicketJqlDiagnostic
{
    public TicketJqlDiagnostic(string code, int position, params object[] arguments)
    {
        Code = code;
        Position = position;
        Arguments = arguments ?? [];
    }

    public string Code { get; }

    /// <summary>1-based character position in the query.</summary>
    public int Position { get; }

    public object[] Arguments { get; }
}

public sealed class TicketJqlToken
{
    public TicketJqlToken(TicketJqlTokenKind kind, string text, int position)
    {
        Kind = kind;
        Text = text;
        Position = position;
    }

    public TicketJqlTokenKind Kind { get; }

    public string Text { get; }

    /// <summary>0-based index of the first character.</summary>
    public int Position { get; }
}

public sealed class TicketJqlValue
{
    private TicketJqlValue(TicketJqlValueKind kind)
    {
        Kind = kind;
    }

    public TicketJqlValueKind Kind { get; }

    public string? Text { get; private init; }

    public decimal? Number { get; private init; }

    public Guid? Guid { get; private init; }

    public DateTime? Instant { get; private init; }

    public int? EnumNumber { get; private init; }

    public string? FunctionName { get; private init; }

    public static TicketJqlValue Word(string text) => new(TicketJqlValueKind.Word) { Text = text };

    public static TicketJqlValue String(string text) => new(TicketJqlValueKind.String) { Text = text };

    public static TicketJqlValue Numeric(decimal number) => new(TicketJqlValueKind.Number) { Number = number };

    public static TicketJqlValue Id(Guid id) => new(TicketJqlValueKind.Guid) { Guid = id };

    public static TicketJqlValue Date(DateTime utc) => new(TicketJqlValueKind.DateTime) { Instant = DateTime.SpecifyKind(utc, DateTimeKind.Utc) };

    public static TicketJqlValue Enum(int number, string name) => new(TicketJqlValueKind.Enum) { EnumNumber = number, Text = name };

    public static TicketJqlValue Function(string name) => new(TicketJqlValueKind.Function) { FunctionName = name };

    public string Display() => Kind switch
    {
        TicketJqlValueKind.String => Text ?? string.Empty,
        TicketJqlValueKind.Word => Text ?? string.Empty,
        TicketJqlValueKind.Number => Number?.ToString() ?? string.Empty,
        TicketJqlValueKind.Guid => Guid?.ToString() ?? string.Empty,
        TicketJqlValueKind.DateTime => Instant?.ToString("o") ?? string.Empty,
        TicketJqlValueKind.Enum => Text ?? EnumNumber?.ToString() ?? string.Empty,
        TicketJqlValueKind.Function => FunctionName ?? string.Empty,
        _ => string.Empty
    };
}

public sealed class TicketJqlFieldRef
{
    private TicketJqlFieldRef(string raw, string canonical, bool isCustom)
    {
        Raw = raw;
        Canonical = canonical;
        IsCustom = isCustom;
    }

    public string Raw { get; }

    public string Canonical { get; }

    public bool IsCustom { get; }

    public static TicketJqlFieldRef FromRaw(string raw)
    {
        if (raw.StartsWith("cf.", StringComparison.OrdinalIgnoreCase) && raw.Length > 3)
        {
            return new TicketJqlFieldRef(raw, raw[3..], true);
        }

        var known = TicketJqlFieldCatalog.Find(raw);
        if (known != null)
        {
            return new TicketJqlFieldRef(raw, known.Name, false);
        }

        return new TicketJqlFieldRef(raw, raw, true);
    }
}

public abstract class TicketJqlNode
{
}

public sealed class TicketJqlAndNode : TicketJqlNode
{
    public TicketJqlAndNode(IReadOnlyList<TicketJqlNode> terms)
    {
        Terms = terms;
    }

    public IReadOnlyList<TicketJqlNode> Terms { get; }
}

public sealed class TicketJqlOrNode : TicketJqlNode
{
    public TicketJqlOrNode(IReadOnlyList<TicketJqlNode> terms)
    {
        Terms = terms;
    }

    public IReadOnlyList<TicketJqlNode> Terms { get; }
}

public sealed class TicketJqlNotNode : TicketJqlNode
{
    public TicketJqlNotNode(TicketJqlNode term)
    {
        Term = term;
    }

    public TicketJqlNode Term { get; }
}

public sealed class TicketJqlCompareNode : TicketJqlNode
{
    public TicketJqlCompareNode(TicketJqlFieldRef field, TicketJqlOperator op, IReadOnlyList<TicketJqlValue> values, int position)
    {
        Field = field;
        Operator = op;
        Values = values;
        Position = position;
    }

    public TicketJqlFieldRef Field { get; }

    public TicketJqlOperator Operator { get; }

    public IReadOnlyList<TicketJqlValue> Values { get; }

    public int Position { get; }
}

public sealed class TicketJqlConstantNode : TicketJqlNode
{
    public TicketJqlConstantNode(bool value)
    {
        Value = value;
    }

    public bool Value { get; }
}

public sealed class TicketJqlSort
{
    public TicketJqlSort(TicketJqlFieldRef field, bool descending, int position)
    {
        Field = field;
        Descending = descending;
        Position = position;
    }

    public TicketJqlFieldRef Field { get; }

    public bool Descending { get; }

    public int Position { get; }
}

public sealed class TicketJqlParseResult
{
    public TicketJqlParseResult(TicketJqlNode? filter, IReadOnlyList<TicketJqlSort> order, IReadOnlyList<TicketJqlDiagnostic> errors)
    {
        Filter = filter;
        Order = order;
        Errors = errors;
    }

    public TicketJqlNode? Filter { get; }

    public IReadOnlyList<TicketJqlSort> Order { get; }

    public IReadOnlyList<TicketJqlDiagnostic> Errors { get; }

    public bool Success => Errors.Count == 0;
}

public sealed class TicketJqlSuggestion
{
    public TicketJqlSuggestion(string insert, int replaceFrom, int replaceTo, string kind)
    {
        Insert = insert;
        ReplaceFrom = replaceFrom;
        ReplaceTo = replaceTo;
        Kind = kind;
    }

    public string Insert { get; }

    public int ReplaceFrom { get; }

    public int ReplaceTo { get; }

    public string Kind { get; }
}
