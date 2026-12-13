namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public static class TicketJqlParser
{
    public const int MaxQueryLength = 4000;

    public static TicketJqlParseResult Parse(string? text)
    {
        text ??= string.Empty;
        if (text.Length > MaxQueryLength)
        {
            return new TicketJqlParseResult(null, [], [new TicketJqlDiagnostic(TicketJqlCodes.TooLong, 1, MaxQueryLength)]);
        }

        var errors = new List<TicketJqlDiagnostic>();
        var tokens = TicketJqlLexer.Tokenize(text, errors);
        if (errors.Count > 0)
        {
            return new TicketJqlParseResult(null, [], errors);
        }

        if (tokens.Count == 1)
        {
            return new TicketJqlParseResult(null, [], []);
        }

        return new Parser(tokens).ParseQuery();
    }

    private sealed class ParseStop : Exception
    {
    }

    private sealed class Parser
    {
        private readonly List<TicketJqlToken> _tokens;
        private readonly List<TicketJqlDiagnostic> _errors = [];
        private int _index;

        public Parser(List<TicketJqlToken> tokens)
        {
            _tokens = tokens;
        }

        public TicketJqlParseResult ParseQuery()
        {
            try
            {
                TicketJqlNode? filter = null;
                if (Peek().Kind is not TicketJqlTokenKind.Order and not TicketJqlTokenKind.End)
                {
                    filter = ParseOr();
                }

                var order = ParseOrder();
                if (Peek().Kind != TicketJqlTokenKind.End)
                {
                    Fail(TicketJqlCodes.UnexpectedToken, Peek(), Peek().Text);
                }

                return new TicketJqlParseResult(filter, order, []);
            }
            catch (ParseStop)
            {
                return new TicketJqlParseResult(null, [], _errors);
            }
        }

        private TicketJqlNode ParseOr()
        {
            var first = ParseAnd();
            if (Peek().Kind != TicketJqlTokenKind.Or)
            {
                return first;
            }

            var terms = new List<TicketJqlNode> { first };
            while (Match(TicketJqlTokenKind.Or))
            {
                terms.Add(ParseAnd());
            }

            return new TicketJqlOrNode(terms);
        }

        private TicketJqlNode ParseAnd()
        {
            var first = ParseNot();
            if (Peek().Kind != TicketJqlTokenKind.And)
            {
                return first;
            }

            var terms = new List<TicketJqlNode> { first };
            while (Match(TicketJqlTokenKind.And))
            {
                terms.Add(ParseNot());
            }

            return new TicketJqlAndNode(terms);
        }

        private TicketJqlNode ParseNot()
        {
            if (!Match(TicketJqlTokenKind.Not))
            {
                return ParsePrimary();
            }

            return new TicketJqlNotNode(ParseNot());
        }

        private TicketJqlNode ParsePrimary()
        {
            if (Match(TicketJqlTokenKind.LeftParen))
            {
                var inner = ParseOr();
                Expect(TicketJqlTokenKind.RightParen, ")");
                return inner;
            }

            return ParsePredicate();
        }

        private TicketJqlNode ParsePredicate()
        {
            if (Peek().Kind == TicketJqlTokenKind.Identifier && LookAhead(1).Kind == TicketJqlTokenKind.LeftParen)
            {
                var name = Peek();
                ParseFunction();
                Fail(TicketJqlCodes.UnexpectedToken, name);
                throw new ParseStop();
            }

            var fieldToken = Expect(TicketJqlTokenKind.Identifier, "field");
            var field = TicketJqlFieldRef.FromRaw(fieldToken.Text);
            var position = fieldToken.Position + 1;

            if (Match(TicketJqlTokenKind.Is))
            {
                var negated = Match(TicketJqlTokenKind.Not);
                Expect(TicketJqlTokenKind.Empty, "EMPTY");
                return new TicketJqlCompareNode(
                    field,
                    negated ? TicketJqlOperator.IsNotEmpty : TicketJqlOperator.IsEmpty,
                    [],
                    position);
            }

            if (Peek().Kind == TicketJqlTokenKind.Not && LookAhead(1).Kind == TicketJqlTokenKind.In)
            {
                Advance();
                Advance();
                return new TicketJqlCompareNode(field, TicketJqlOperator.NotIn, ParseList(), position);
            }

            if (Match(TicketJqlTokenKind.In))
            {
                return new TicketJqlCompareNode(field, TicketJqlOperator.In, ParseList(), position);
            }

            var op = ParseOperator();
            return new TicketJqlCompareNode(field, op, [ParseValue()], position);
        }

        private TicketJqlOperator ParseOperator()
        {
            var token = Peek();
            var op = token.Kind switch
            {
                TicketJqlTokenKind.Equal => TicketJqlOperator.Equal,
                TicketJqlTokenKind.NotEqual => TicketJqlOperator.NotEqual,
                TicketJqlTokenKind.Contains => TicketJqlOperator.Contains,
                TicketJqlTokenKind.GreaterThan => TicketJqlOperator.GreaterThan,
                TicketJqlTokenKind.GreaterThanOrEqual => TicketJqlOperator.GreaterThanOrEqual,
                TicketJqlTokenKind.LessThan => TicketJqlOperator.LessThan,
                TicketJqlTokenKind.LessThanOrEqual => TicketJqlOperator.LessThanOrEqual,
                _ => (TicketJqlOperator?)null
            };
            if (!op.HasValue)
            {
                Fail(TicketJqlCodes.Expected, token, "operator");
            }

            Advance();
            return op!.Value;
        }

        private List<TicketJqlValue> ParseList()
        {
            Expect(TicketJqlTokenKind.LeftParen, "(");
            var values = new List<TicketJqlValue>();
            if (Check(TicketJqlTokenKind.RightParen))
            {
                Fail(TicketJqlCodes.EmptyIn, Peek());
            }

            values.Add(ParseValue());
            while (Match(TicketJqlTokenKind.Comma))
            {
                values.Add(ParseValue());
            }

            Expect(TicketJqlTokenKind.RightParen, ")");
            return values;
        }

        private TicketJqlValue ParseValue()
        {
            var token = Peek();
            switch (token.Kind)
            {
                case TicketJqlTokenKind.String:
                    Advance();
                    return TicketJqlValue.String(token.Text);
                case TicketJqlTokenKind.Number:
                    Advance();
                    return decimal.TryParse(token.Text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number)
                        ? TicketJqlValue.Numeric(number)
                        : TicketJqlValue.Word(token.Text);
                case TicketJqlTokenKind.Identifier:
                    if (LookAhead(1).Kind == TicketJqlTokenKind.LeftParen)
                    {
                        return ParseFunction();
                    }

                    Advance();
                    return TicketJqlValue.Word(token.Text);
                default:
                    Fail(TicketJqlCodes.Expected, token, "value");
                    return TicketJqlValue.Word(string.Empty);
            }
        }

        private TicketJqlValue ParseFunction()
        {
            var name = Advance();
            Expect(TicketJqlTokenKind.LeftParen, "(");
            if (!Check(TicketJqlTokenKind.RightParen))
            {
                Fail(TicketJqlCodes.FunctionArgs, Peek(), name.Text);
            }

            Expect(TicketJqlTokenKind.RightParen, ")");
            return TicketJqlValue.Function(name.Text);
        }

        private List<TicketJqlSort> ParseOrder()
        {
            if (!Match(TicketJqlTokenKind.Order))
            {
                return [];
            }

            Expect(TicketJqlTokenKind.By, "BY");
            var sorts = new List<TicketJqlSort> { ParseSortItem() };
            while (Match(TicketJqlTokenKind.Comma))
            {
                sorts.Add(ParseSortItem());
            }

            return sorts;
        }

        private TicketJqlSort ParseSortItem()
        {
            var fieldToken = Expect(TicketJqlTokenKind.Identifier, "field");
            var descending = false;
            if (Match(TicketJqlTokenKind.Desc))
            {
                descending = true;
            }
            else
            {
                Match(TicketJqlTokenKind.Asc);
            }

            return new TicketJqlSort(TicketJqlFieldRef.FromRaw(fieldToken.Text), descending, fieldToken.Position + 1);
        }

        private TicketJqlToken Peek() => _tokens[_index];

        private TicketJqlToken LookAhead(int offset)
        {
            var index = _index + offset;
            return index >= _tokens.Count ? _tokens[^1] : _tokens[index];
        }

        private bool Check(TicketJqlTokenKind kind) => Peek().Kind == kind;

        private TicketJqlToken Advance()
        {
            var token = Peek();
            if (token.Kind != TicketJqlTokenKind.End)
            {
                _index++;
            }

            return token;
        }

        private bool Match(TicketJqlTokenKind kind)
        {
            if (!Check(kind))
            {
                return false;
            }

            Advance();
            return true;
        }

        private TicketJqlToken Expect(TicketJqlTokenKind kind, string expected)
        {
            if (Check(kind))
            {
                return Advance();
            }

            Fail(TicketJqlCodes.Expected, Peek(), expected);
            return Peek();
        }

        private void Fail(string code, TicketJqlToken token, params object[] arguments)
        {
            var position = token.Position + 1;
            var text = token.Kind == TicketJqlTokenKind.End ? "end" : token.Text;
            TicketJqlDiagnostic diagnostic = code switch
            {
                TicketJqlCodes.UnexpectedToken => new TicketJqlDiagnostic(code, position, text, position),
                TicketJqlCodes.Expected => new TicketJqlDiagnostic(code, position, arguments.Length > 0 ? arguments[0] : "token", position),
                _ => new TicketJqlDiagnostic(code, position, arguments)
            };
            _errors.Add(diagnostic);
            throw new ParseStop();
        }
    }
}
