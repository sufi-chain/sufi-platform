using System.Text.Json;
using System.Text.RegularExpressions;
using Scriban;
using Scriban.Parsing;
using Scriban.Syntax;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Turns Scriban parse and render failures into localized business errors,
/// and lists template tokens the caller did not supply.
/// </summary>
public static class TemplatePreviewDiagnostics
{
    private static readonly Regex RuntimeDetailPattern = new(
        @"^\d+,\d+\s*:\s*error\s*:\s*",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> ScribanKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "if", "else", "else if", "end", "for", "while", "break", "continue", "func", "ret",
        "capture", "readonly", "import", "with", "wrap", "case", "when", "include",
        "true", "false", "null", "and", "or", "not", "in", "empty"
    };

    public static void ThrowIfInvalid(string? content)
    {
        var parsed = Template.Parse(TemplateContentAnalyzer.NormalizeLegacySyntax(content));
        if (!parsed.HasErrors)
        {
            return;
        }

        throw ParseFailure(parsed.Messages[0]);
    }

    public static BusinessException ParseFailure(LogMessage message)
    {
        var exception = new BusinessException(SufiComDomainErrorCodes.TemplateParseFailed);
        exception.WithData("Line", DisplayPosition(message.Span.Start.Line));
        exception.WithData("Column", DisplayPosition(message.Span.Start.Column));
        exception.WithData("Detail", message.Message ?? string.Empty);
        return exception;
    }

    public static BusinessException RuntimeFailure(ScriptRuntimeException exception)
    {
        var detail = RuntimeDetailPattern.Replace(exception.Message ?? string.Empty, string.Empty);
        var businessException = new BusinessException(SufiComDomainErrorCodes.TemplateParseFailed);
        businessException.WithData("Line", DisplayPosition(exception.Span.Start.Line));
        businessException.WithData("Column", DisplayPosition(exception.Span.Start.Column));
        businessException.WithData("Detail", string.IsNullOrWhiteSpace(detail) ? exception.Message : detail);
        return businessException;
    }

    public static IReadOnlyList<string> FindUnprovidedVariables(
        string? content,
        IEnumerable<KeyValuePair<string, object>>? data)
    {
        var provided = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (data != null)
        {
            foreach (var pair in data)
            {
                if (HasProvidedValue(pair.Value))
                {
                    provided.Add(pair.Key);
                }
            }
        }

        foreach (var builtin in TemplateBuiltinVariables.All)
        {
            provided.Add(builtin.Key);
        }

        return TemplateContentAnalyzer.ExtractScribanTokens(content)
            .Where(token => !ScribanKeywords.Contains(token) && !provided.Contains(token))
            .ToList();
    }

    public static object CoerceValue(object? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        if (value is not JsonElement element)
        {
            return value;
        }

        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number when element.TryGetInt64(out var integer) => integer,
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
            _ => element.GetRawText()
        };
    }

    private static bool HasProvidedValue(object? value)
    {
        value = value is JsonElement ? CoerceValue(value) : value;
        return value switch
        {
            null => false,
            string text => !string.IsNullOrWhiteSpace(text),
            _ => true
        };
    }

    private static int DisplayPosition(int zeroBased) => zeroBased < 0 ? 1 : zeroBased + 1;
}
