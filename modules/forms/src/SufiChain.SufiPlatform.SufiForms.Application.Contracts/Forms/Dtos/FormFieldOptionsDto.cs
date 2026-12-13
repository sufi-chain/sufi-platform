using System.Text.Json;
using System.Text.Json.Serialization;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

/// <summary>
/// Typed field options stored in <c>FormField.OptionsJson</c>.
/// Shape is shared by designer UI and dynamic data-entry editors.
/// </summary>
public class FormFieldOptionsDto
{
    [JsonPropertyName("placeholder")]
    public string? Placeholder { get; set; }

    [JsonPropertyName("helpText")]
    public string? HelpText { get; set; }

    [JsonPropertyName("maxLength")]
    public int? MaxLength { get; set; }

    [JsonPropertyName("pattern")]
    public string? Pattern { get; set; }

    [JsonPropertyName("min")]
    public decimal? Min { get; set; }

    [JsonPropertyName("max")]
    public decimal? Max { get; set; }

    [JsonPropertyName("step")]
    public decimal? Step { get; set; }

    [JsonPropertyName("rows")]
    public int? Rows { get; set; }

    [JsonPropertyName("maxStars")]
    public int? MaxStars { get; set; }

    [JsonPropertyName("defaultCurrencyCode")]
    public string? DefaultCurrencyCode { get; set; }

    /// <summary>When true, percentage is stored/edited as 0–1; otherwise 0–100.</summary>
    [JsonPropertyName("percentageAsFraction")]
    public bool PercentageAsFraction { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("parentFieldName")]
    public string? ParentFieldName { get; set; }

    [JsonPropertyName("entityType")]
    public string? EntityType { get; set; }

    [JsonPropertyName("formKey")]
    public string? FormKey { get; set; }

    [JsonPropertyName("accept")]
    public string? Accept { get; set; }

    [JsonPropertyName("columnCount")]
    public int? ColumnCount { get; set; }

    [JsonPropertyName("consentLabel")]
    public string? ConsentLabel { get; set; }

    [JsonPropertyName("options")]
    public List<FormFieldOptionItemDto> Options { get; set; } = new();
}

/// <summary>Single choice option (Select / Radio / CheckboxGroup / …).</summary>
public class FormFieldOptionItemDto
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("color")]
    public string? Color { get; set; }
}

/// <summary>Serialize / deserialize helpers for <see cref="FormFieldOptionsDto"/>.</summary>
public static class FormFieldOptionsJson
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public static FormFieldOptionsDto Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new FormFieldOptionsDto();
        }

        try
        {
            return JsonSerializer.Deserialize<FormFieldOptionsDto>(json, SerializerOptions)
                   ?? new FormFieldOptionsDto();
        }
        catch
        {
            return new FormFieldOptionsDto();
        }
    }

    public static string? Serialize(FormFieldOptionsDto? options)
    {
        if (options == null)
        {
            return null;
        }

        // Drop empty choice rows before serialize.
        options.Options = options.Options
            .Where(o => !string.IsNullOrWhiteSpace(o.Key) || !string.IsNullOrWhiteSpace(o.Label))
            .Select(o =>
            {
                o.Key = string.IsNullOrWhiteSpace(o.Key) ? Slugify(o.Label) : o.Key.Trim();
                o.Label = string.IsNullOrWhiteSpace(o.Label) ? o.Key : o.Label.Trim();
                return o;
            })
            .Where(o => !string.IsNullOrWhiteSpace(o.Key))
            .ToList();

        var hasContent =
            !string.IsNullOrWhiteSpace(options.Placeholder) ||
            !string.IsNullOrWhiteSpace(options.HelpText) ||
            options.MaxLength.HasValue ||
            !string.IsNullOrWhiteSpace(options.Pattern) ||
            options.Min.HasValue ||
            options.Max.HasValue ||
            options.Step.HasValue ||
            options.Rows.HasValue ||
            options.MaxStars.HasValue ||
            !string.IsNullOrWhiteSpace(options.DefaultCurrencyCode) ||
            options.PercentageAsFraction ||
            !string.IsNullOrWhiteSpace(options.Language) ||
            !string.IsNullOrWhiteSpace(options.ParentFieldName) ||
            !string.IsNullOrWhiteSpace(options.EntityType) ||
            !string.IsNullOrWhiteSpace(options.FormKey) ||
            !string.IsNullOrWhiteSpace(options.Accept) ||
            !string.IsNullOrWhiteSpace(options.ConsentLabel) ||
            options.Options.Count > 0;

        if (!hasContent)
        {
            return null;
        }

        return JsonSerializer.Serialize(options, SerializerOptions);
    }

    public static bool NeedsChoiceOptions(FormFieldType type) => type is
        FormFieldType.Select or FormFieldType.MultiSelect or FormFieldType.Radio
        or FormFieldType.CheckboxGroup or FormFieldType.Autocomplete or FormFieldType.CascadingSelect
        or FormFieldType.Status or FormFieldType.Priority or FormFieldType.Ranking
        or FormFieldType.Likert or FormFieldType.Matrix;

    public static bool NeedsNumericBounds(FormFieldType type) => type is
        FormFieldType.Integer or FormFieldType.Decimal or FormFieldType.Percentage
        or FormFieldType.Slider or FormFieldType.Rating or FormFieldType.Progress
        or FormFieldType.NumericRange or FormFieldType.Year;

    public static bool NeedsTextConstraints(FormFieldType type) => type is
        FormFieldType.Text or FormFieldType.TextArea or FormFieldType.RichText
        or FormFieldType.Html or FormFieldType.Markdown or FormFieldType.Code
        or FormFieldType.Password or FormFieldType.Email or FormFieldType.Phone
        or FormFieldType.Url or FormFieldType.IpAddress or FormFieldType.NationalCode
        or FormFieldType.Iban or FormFieldType.PostalCode or FormFieldType.Country
        or FormFieldType.Culture or FormFieldType.Barcode or FormFieldType.QrCode
        or FormFieldType.ReadOnlyText or FormFieldType.Hidden;

    public static bool NeedsRows(FormFieldType type) => type is
        FormFieldType.TextArea or FormFieldType.RichText or FormFieldType.Html
        or FormFieldType.Markdown or FormFieldType.Code or FormFieldType.Json
        or FormFieldType.StringList or FormFieldType.IntegerList or FormFieldType.DecimalList
        or FormFieldType.GuidList or FormFieldType.DateList or FormFieldType.ObjectList
        or FormFieldType.StringDictionary or FormFieldType.IntegerDictionary
        or FormFieldType.DecimalDictionary or FormFieldType.BooleanDictionary
        or FormFieldType.GuidDictionary or FormFieldType.LocalizedString
        or FormFieldType.ObjectDictionary or FormFieldType.EmailList
        or FormFieldType.PhoneList or FormFieldType.UrlList;

    private static string Slugify(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return Guid.NewGuid().ToString("N")[..8];
        }

        var chars = label.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var slug = new string(chars).Trim('-');
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}
