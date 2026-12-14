namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Builds preview/render data from variable metadata.
/// </summary>
public static class TemplatePreviewDataBuilder
{
    public static Dictionary<string, object> MergeSampleData(
        IEnumerable<TemplateVariableSample> variables,
        Dictionary<string, object>? existingData = null)
    {
        var data = existingData == null
            ? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object>(existingData, StringComparer.OrdinalIgnoreCase);

        foreach (var variable in variables)
        {
            if (data.ContainsKey(variable.Key))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(variable.SampleValue))
            {
                data[variable.Key] = variable.SampleValue;
            }
            else if (!string.IsNullOrWhiteSpace(variable.DefaultValue))
            {
                data[variable.Key] = variable.DefaultValue;
            }
        }

        return data;
    }
}

public readonly struct TemplateVariableSample
{
    public TemplateVariableSample(string key, string? sampleValue, string? defaultValue)
    {
        Key = key;
        SampleValue = sampleValue;
        DefaultValue = defaultValue;
    }

    public string Key { get; }
    public string? SampleValue { get; }
    public string? DefaultValue { get; }
}
