using SufiChain.SufiPlatform.SufiForms.Records.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>Renders a record field, preferring resolved lookup labels over the stored id.</summary>
public static class FormRecordLookupText
{
    public static string Format(FormRecordDto record, string fieldName)
    {
        if (record.LookupDisplayValues.TryGetValue(fieldName, out var labels) && labels.Count > 0)
        {
            return string.Join(", ", labels.Select(label =>
                string.IsNullOrWhiteSpace(label.DisplayName) ? label.Id.ToString() : label.DisplayName));
        }

        if (!record.Values.TryGetValue(fieldName, out var value) || value is null)
        {
            return string.Empty;
        }

        return value.ToString() ?? string.Empty;
    }
}
