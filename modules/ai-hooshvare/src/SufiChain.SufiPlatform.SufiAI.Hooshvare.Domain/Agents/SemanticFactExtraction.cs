using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public readonly record struct ExtractedSemanticFact(string Key, string Value, double Confidence, Guid? DeclaredTenantId);

/// <summary>
/// Parses a model JSON object into semantic facts. <c>fact: key = value</c> lines are not facts.
/// A fact that names another tenant is dropped.
/// </summary>
public static class SemanticFactExtraction
{
    public const int MaxKeyLength = 128;

    public const int MaxValueLength = 4000;

    public static bool ScopeMatches(Guid? requestedTenantId, Guid? currentTenantId)
    {
        return requestedTenantId == currentTenantId;
    }

    public static IReadOnlyList<ExtractedSemanticFact> Parse(string? modelText)
    {
        var json = Unwrap(modelText);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<ExtractedSemanticFact>();
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("facts", out var facts))
            {
                return ReadFacts(facts);
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                return ReadFacts(root);
            }
        }
        catch (JsonException)
        {
            return Array.Empty<ExtractedSemanticFact>();
        }

        return Array.Empty<ExtractedSemanticFact>();
    }

    public static IReadOnlyList<ExtractedSemanticFact> ForTenant(Guid? tenantId, IEnumerable<ExtractedSemanticFact> facts)
    {
        return facts.Where(fact => fact.DeclaredTenantId is null || fact.DeclaredTenantId == tenantId).ToList();
    }

    private static IReadOnlyList<ExtractedSemanticFact> ReadFacts(JsonElement facts)
    {
        if (facts.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<ExtractedSemanticFact>();
        }

        var parsed = new List<ExtractedSemanticFact>();
        foreach (var item in facts.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var key = ReadString(item, "key");
            var value = ReadString(item, "value");
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (key.Length > MaxKeyLength)
            {
                key = key[..MaxKeyLength];
            }

            if (value.Length > MaxValueLength)
            {
                value = value[..MaxValueLength];
            }

            var confidence = 0.5d;
            if (item.TryGetProperty("confidence", out var confidenceElement)
                && confidenceElement.ValueKind == JsonValueKind.Number
                && confidenceElement.TryGetDouble(out var parsedConfidence))
            {
                confidence = parsedConfidence;
            }

            Guid? declaredTenant = null;
            var tenantText = ReadString(item, "tenantId");
            if (Guid.TryParse(tenantText, out var tenantId))
            {
                declaredTenant = tenantId;
            }

            parsed.Add(new ExtractedSemanticFact(key.Trim(), value.Trim(), Math.Clamp(confidence, 0d, 1d), declaredTenant));
        }

        return parsed;
    }

    private static string? ReadString(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static string? Unwrap(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstBreak = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (firstBreak >= 0 && lastFence > firstBreak)
            {
                trimmed = trimmed[(firstBreak + 1)..lastFence].Trim();
            }
        }

        var start = trimmed.IndexOfAny(['{', '[']);
        var end = Math.Max(trimmed.LastIndexOf('}'), trimmed.LastIndexOf(']'));
        if (start >= 0 && end > start)
        {
            return trimmed[start..(end + 1)];
        }

        return trimmed;
    }
}
