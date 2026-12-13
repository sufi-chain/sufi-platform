namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class GatewayParameterEditor
{
    public static Dictionary<string, string> Merge(
        ProviderDescriptor descriptor,
        IReadOnlyDictionary<string, string?> submitted,
        IReadOnlyDictionary<string, string>? existingPlaintext,
        IReadOnlyDictionary<string, string>? existingCiphertext,
        IReadOnlyCollection<string>? clearedParameterNames = null)
    {
        var allowedNames = descriptor.Parameters
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var secretNames = descriptor.Parameters
            .Where(parameter => parameter.IsSecret)
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cleared = clearedParameterNames?.ToHashSet(StringComparer.OrdinalIgnoreCase)
            ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in submitted.Where(parameter => allowedNames.Contains(parameter.Key)))
        {
            if (cleared.Contains(parameter.Key))
            {
                continue;
            }

            string? preserved = null;
            string? storedCiphertext = null;
            existingPlaintext?.TryGetValue(parameter.Key, out preserved);
            existingCiphertext?.TryGetValue(parameter.Key, out storedCiphertext);
            if (parameter.Value == GatewayMapping.MaskedSecret && preserved != null)
            {
                result[parameter.Key] = preserved;
            }
            else if (preserved != null
                && storedCiphertext != null
                && string.Equals(parameter.Value, storedCiphertext, StringComparison.Ordinal))
            {
                result[parameter.Key] = preserved;
            }
            else if (!parameter.Value.IsNullOrWhiteSpace())
            {
                result[parameter.Key] = parameter.Value!;
            }
            else if (secretNames.Contains(parameter.Key) && preserved != null)
            {
                result[parameter.Key] = preserved;
            }
        }

        if (existingPlaintext != null)
        {
            foreach (var stored in existingPlaintext)
            {
                if (!secretNames.Contains(stored.Key)
                    || cleared.Contains(stored.Key)
                    || result.ContainsKey(stored.Key)
                    || !allowedNames.Contains(stored.Key))
                {
                    continue;
                }

                if (!submitted.TryGetValue(stored.Key, out var value)
                    || value.IsNullOrWhiteSpace()
                    || value == GatewayMapping.MaskedSecret)
                {
                    result[stored.Key] = stored.Value;
                }
            }
        }

        return result;
    }
}
