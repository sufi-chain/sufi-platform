using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiBlazor.Utilities.DateUtils;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

public partial class DynamicFieldEditor : SufiFormsComponentBase
{
    private readonly Dictionary<string, string?> _textValues = new();
    private readonly Dictionary<Guid, TagDto> _tagDtoCache = new();
    private FormFieldOptionsDto _options = new();

    [Parameter] public FormFieldDto Field { get; set; } = default!;
    [Parameter] public Dictionary<string, object?> Values { get; set; } = default!;
    [Parameter] public EventCallback<Dictionary<string, object?>> ValuesChanged { get; set; }

    /// <summary>Tag scope resolved from the form definition's TagScope. Pass from parent.</summary>
    [Parameter] public string TagScope { get; set; } = string.Empty;

    protected FormFieldOptionsDto Options => _options;

    protected override void OnParametersSet()
    {
        _options = FormFieldOptionsJson.Parse(Field.OptionsJson);
        SyncText("value", ReadStringValue());
        SyncText("json", ReadJsonStringValue());
        SyncText("from", ReadRangeField("from"));
        SyncText("to", ReadRangeField("to"));
        SyncText("amount", ReadCurrencyField("amount"));
        SyncText("currencyCode", ReadCurrencyField("currencyCode") ?? _options.DefaultCurrencyCode);
        SyncText("line1", ReadAddressField("line1"));
        SyncText("line2", ReadAddressField("line2"));
        SyncText("city", ReadAddressField("city"));
        SyncText("state", ReadAddressField("state"));
        SyncText("postalCode", ReadAddressField("postalCode"));
        SyncText("country", ReadAddressField("country"));
        SyncText("entityType", ReadEntityLookupField("entityType") ?? _options.EntityType);
        SyncText("entityId", ReadEntityLookupField("id"));
    }

    private void SyncText(string key, string? value) => _textValues[key] = value;

    private string? GetTextValue(string key = "value") => _textValues.GetValueOrDefault(key);

    private Expression<Func<string?>> GetTextValueExpression(string key = "value")
    {
        if (!_textValues.ContainsKey(key))
        {
            _textValues[key] = null;
        }

        return () => _textValues[key];
    }

    private async Task SetTextValueAsync(string? value, string key = "value")
    {
        _textValues[key] = value;

        switch (key)
        {
            case "value":
                Values[Field.Name] = value;
                break;
            case "json":
                ApplyJsonValue(value);
                break;
            case "from":
            case "to":
                WriteRangeField(key, value);
                break;
            case "amount":
            case "currencyCode":
                WriteCurrencyField(key, value);
                break;
            case "line1":
            case "line2":
            case "city":
            case "state":
            case "postalCode":
            case "country":
                WriteAddressField(key, value);
                break;
            case "entityType":
                WriteEntityLookupField("entityType", value);
                break;
            case "entityId":
                WriteEntityLookupField("id", value);
                break;
            default:
                Values[Field.Name] = value;
                break;
        }

        await ValuesChanged.InvokeAsync(Values);
    }

    private string? ReadStringValue()
    {
        if (Values.TryGetValue(Field.Name, out var value))
        {
            return value?.ToString();
        }

        return null;
    }

    private bool GetBoolValue()
    {
        if (Values.TryGetValue(Field.Name, out var value))
        {
            if (value is bool b)
            {
                return b;
            }

            if (bool.TryParse(value?.ToString(), out var parsed))
            {
                return parsed;
            }
        }

        return false;
    }

    private string? ReadJsonStringValue()
    {
        if (Values.TryGetValue(Field.Name, out var value) && value != null)
        {
            if (value is string s)
            {
                return s;
            }

            return JsonSerializer.Serialize(value);
        }

        return null;
    }

    private string? ReadRangeField(string key)
    {
        if (Values.TryGetValue(Field.Name, out var value) && value is Dictionary<string, object?> dict &&
            dict.TryGetValue(key, out var v))
        {
            return v?.ToString();
        }

        return null;
    }

    private string? ReadCurrencyField(string key)
    {
        if (Values.TryGetValue(Field.Name, out var value) && value is Dictionary<string, object?> dict &&
            dict.TryGetValue(key, out var v))
        {
            return v?.ToString();
        }

        return null;
    }

    private string? ReadAddressField(string key)
    {
        if (Values.TryGetValue(Field.Name, out var value) && value is Dictionary<string, object?> dict &&
            dict.TryGetValue(key, out var v))
        {
            return v?.ToString();
        }

        return null;
    }

    private string? ReadEntityLookupField(string key)
    {
        if (Values.TryGetValue(Field.Name, out var value) && value is Dictionary<string, object?> dict &&
            dict.TryGetValue(key, out var v))
        {
            return v?.ToString();
        }

        return null;
    }

    private bool IsMultiSelected(string key)
    {
        if (Values.TryGetValue(Field.Name, out var value) && value is List<string> list)
        {
            return list.Contains(key);
        }

        return false;
    }

    private List<(string Key, string Label)> GetOptions()
    {
        return _options.Options
            .Where(o => !string.IsNullOrWhiteSpace(o.Key))
            .Select(o => (o.Key, string.IsNullOrWhiteSpace(o.Label) ? o.Key : o.Label))
            .ToList();
    }

    private string GetCheckboxLabel() =>
        !string.IsNullOrWhiteSpace(_options.ConsentLabel) ? _options.ConsentLabel! : Field.DisplayName;

    private int GetTextAreaRows() => _options.Rows is > 0 ? _options.Rows.Value : 4;

    private string? GetPlaceholder(string? fallback = null) =>
        string.IsNullOrWhiteSpace(_options.Placeholder) ? fallback : _options.Placeholder;

    private string? GetHelperText() =>
        string.IsNullOrWhiteSpace(_options.HelpText) ? null : _options.HelpText;

    private string GetNumericHelper()
    {
        var parts = new List<string>();
        if (_options.Min.HasValue)
        {
            parts.Add($"{L["Forms.Options.Min"]}: {_options.Min}");
        }

        if (_options.Max.HasValue)
        {
            parts.Add($"{L["Forms.Options.Max"]}: {_options.Max}");
        }

        if (_options.Step.HasValue)
        {
            parts.Add($"{L["Forms.Options.Step"]}: {_options.Step}");
        }

        if (!string.IsNullOrWhiteSpace(_options.HelpText))
        {
            parts.Add(_options.HelpText!);
        }

        return parts.Count == 0 ? string.Empty : string.Join(" · ", parts);
    }

    private decimal GetSliderMin() => _options.Min ?? 0;
    private decimal GetSliderMax() => _options.Max ?? 100;
    private decimal GetSliderStep() => _options.Step ?? 1;

    private decimal? GetSliderValue()
    {
        if (Values.TryGetValue(Field.Name, out var value) && value != null &&
            decimal.TryParse(value.ToString(), out var parsed))
        {
            return parsed;
        }

        return GetSliderMin();
    }

    private async Task SetSliderValueAsync(decimal? value)
    {
        Values[Field.Name] = value;
        _textValues["value"] = value?.ToString();
        await ValuesChanged.InvokeAsync(Values);
    }

    private async Task SetValueAsync(object? value)
    {
        if (value is string s)
        {
            _textValues["value"] = s;
        }

        Values[Field.Name] = value;
        await ValuesChanged.InvokeAsync(Values);
    }

    private void ApplyJsonValue(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            Values[Field.Name] = null;
            return;
        }

        try
        {
            Values[Field.Name] = JsonSerializer.Deserialize<object>(json);
        }
        catch
        {
            Values[Field.Name] = json;
        }
    }

    private void WriteRangeField(string key, string? value)
    {
        if (!Values.TryGetValue(Field.Name, out var existing) || existing is not Dictionary<string, object?> dict)
        {
            dict = new Dictionary<string, object?>();
            Values[Field.Name] = dict;
        }

        dict[key] = value;
    }

    private void WriteCurrencyField(string key, string? value)
    {
        if (!Values.TryGetValue(Field.Name, out var existing) || existing is not Dictionary<string, object?> dict)
        {
            dict = new Dictionary<string, object?>();
            Values[Field.Name] = dict;
        }

        dict[key] = value;
    }

    private void WriteAddressField(string key, string? value)
    {
        if (!Values.TryGetValue(Field.Name, out var existing) || existing is not Dictionary<string, object?> dict)
        {
            dict = new Dictionary<string, object?>();
            Values[Field.Name] = dict;
        }

        dict[key] = value;
    }

    private void WriteEntityLookupField(string key, string? value)
    {
        if (!Values.TryGetValue(Field.Name, out var existing) || existing is not Dictionary<string, object?> dict)
        {
            dict = new Dictionary<string, object?>();
            Values[Field.Name] = dict;
        }

        dict[key] = value;
    }

    private async Task ToggleMultiSelectAsync(string key, bool selected)
    {
        if (!Values.TryGetValue(Field.Name, out var existing) || existing is not List<string> list)
        {
            list = [];
            Values[Field.Name] = list;
        }

        if (selected && !list.Contains(key))
        {
            list.Add(key);
        }
        else if (!selected)
        {
            list.Remove(key);
        }

        await ValuesChanged.InvokeAsync(Values);
    }

    private IReadOnlyList<TagDto> GetTagSelectedItems()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return [];
        }

        if (value is TagDto single)
        {
            return [single];
        }

        if (value is List<TagDto> list)
        {
            return list;
        }

        if (value is Guid guid)
        {
            return _tagDtoCache.TryGetValue(guid, out var dto) ? [dto] : [];
        }

        if (value is IEnumerable<object> objects)
        {
            var result = new List<TagDto>();
            foreach (var item in objects)
            {
                if (item is TagDto tagDto)
                {
                    result.Add(tagDto);
                }
                else if (item is Guid id && _tagDtoCache.TryGetValue(id, out var cached))
                {
                    result.Add(cached);
                }
                else if (Guid.TryParse(item?.ToString(), out var parsed) && _tagDtoCache.TryGetValue(parsed, out var cached2))
                {
                    result.Add(cached2);
                }
            }

            return result;
        }

        return [];
    }

    private async Task SetTagValueAsync(IReadOnlyList<TagDto> tags, bool isMulti)
    {
        foreach (var tag in tags)
        {
            _tagDtoCache[tag.Id] = tag;
        }

        Values[Field.Name] = isMulti
            ? tags.Select(t => t.Id).ToList()
            : tags.FirstOrDefault()?.Id;

        await ValuesChanged.InvokeAsync(Values);
    }

    private Guid? GetGuidValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return null;
        }

        if (value is Guid guid)
        {
            return guid;
        }

        return Guid.TryParse(value.ToString(), out var parsed) ? parsed : null;
    }

    private async Task SetGuidValueAsync(Guid? value)
    {
        Values[Field.Name] = value;
        await ValuesChanged.InvokeAsync(Values);
    }

    private IReadOnlyCollection<Guid> GetGuidListValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return Array.Empty<Guid>();
        }

        if (value is IEnumerable<Guid> guids)
        {
            return guids.ToList();
        }

        if (value is IEnumerable<object> objects)
        {
            return objects
                .Select(o => o is Guid g ? g : Guid.TryParse(o?.ToString(), out var p) ? p : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .ToList();
        }

        return Array.Empty<Guid>();
    }

    private async Task SetGuidListValueAsync(IReadOnlyList<Guid> value)
    {
        Values[Field.Name] = value.ToList();
        await ValuesChanged.InvokeAsync(Values);
    }

    // ──────────────────────────────────────────────────────────────
    // Typed value helpers (date / time / number / tri-state)
    // ──────────────────────────────────────────────────────────────

    private static string? ToIso(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? ToIso(TimeOnly? time) => time?.ToString("HH:mm", CultureInfo.InvariantCulture);

    private DateOnly? GetDateOnlyValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return null;
        }

        if (value is DateOnly d)
        {
            return d;
        }

        if (value is DateTime dt)
        {
            return DateOnly.FromDateTime(dt);
        }

        return DateOnly.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
    }

    private async Task SetDateOnlyValueAsync(DateOnly? value)
    {
        var iso = ToIso(value);
        Values[Field.Name] = iso;
        _textValues["value"] = iso;
        await ValuesChanged.InvokeAsync(Values);
    }

    private TimeOnly? GetTimeOnlyValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return null;
        }

        if (value is TimeOnly t)
        {
            return t;
        }

        if (value is DateTime dt)
        {
            return TimeOnly.FromDateTime(dt);
        }

        return TimeOnly.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
    }

    private async Task SetTimeOnlyValueAsync(TimeOnly? value)
    {
        var iso = ToIso(value);
        Values[Field.Name] = iso;
        _textValues["value"] = iso;
        await ValuesChanged.InvokeAsync(Values);
    }

    private SbDateRange? GetDateRangeValue()
    {
        var from = ReadRangeField("from");
        var to = ReadRangeField("to");
        if (string.IsNullOrWhiteSpace(from) && string.IsNullOrWhiteSpace(to))
        {
            return null;
        }

        var start = DateOnly.TryParse(from, CultureInfo.InvariantCulture, DateTimeStyles.None, out var s) ? s : (DateOnly?)null;
        var end = DateOnly.TryParse(to, CultureInfo.InvariantCulture, DateTimeStyles.None, out var e) ? e : (DateOnly?)null;
        return new SbDateRange(start, end);
    }

    private async Task SetDateRangeValueAsync(SbDateRange? range)
    {
        WriteRangeField("from", ToIso(range?.Start));
        WriteRangeField("to", ToIso(range?.End));
        await ValuesChanged.InvokeAsync(Values);
    }

    private DateOnly? GetDateTimeDatePart()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return null;
        }

        if (DateTime.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
        {
            return DateOnly.FromDateTime(dt);
        }

        return DateOnly.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    }

    private TimeOnly? GetDateTimeTimePart()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return null;
        }

        if (DateTime.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
        {
            return TimeOnly.FromDateTime(dt);
        }

        return TimeOnly.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
    }

    private async Task SetDateTimeDatePartAsync(DateOnly? date)
    {
        if (date is null)
        {
            Values[Field.Name] = null;
        }
        else
        {
            var time = GetDateTimeTimePart() ?? TimeOnly.MinValue;
            Values[Field.Name] = new DateTime(date.Value, time).ToString("o", CultureInfo.InvariantCulture);
        }

        _textValues["value"] = Values[Field.Name]?.ToString();
        await ValuesChanged.InvokeAsync(Values);
    }

    private async Task SetDateTimeTimePartAsync(TimeOnly? time)
    {
        if (time is null)
        {
            Values[Field.Name] = null;
        }
        else
        {
            var date = GetDateTimeDatePart() ?? DateOnly.MinValue;
            Values[Field.Name] = new DateTime(date, time.Value).ToString("o", CultureInfo.InvariantCulture);
        }

        _textValues["value"] = Values[Field.Name]?.ToString();
        await ValuesChanged.InvokeAsync(Values);
    }

    private int GetIntValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return 0;
        }

        if (value is int i)
        {
            return i;
        }

        if (value is long l)
        {
            return (int)l;
        }

        if (value is decimal dm)
        {
            return (int)dm;
        }

        if (value is double dbl)
        {
            return (int)dbl;
        }

        return int.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    private async Task SetIntValueAsync(int value)
    {
        Values[Field.Name] = value;
        _textValues["value"] = value.ToString(CultureInfo.InvariantCulture);
        await ValuesChanged.InvokeAsync(Values);
    }

    private int? GetIntMin() => _options.Min.HasValue ? (int)_options.Min.Value : null;
    private int? GetIntMax() => _options.Max.HasValue ? (int)_options.Max.Value : null;
    private int? GetIntStep() => _options.Step.HasValue ? (int)_options.Step.Value : null;
    private int GetRatingMax() => _options.MaxStars is > 0 ? _options.MaxStars.Value : 5;

    private SbCodeLanguage ResolveCodeLanguage()
    {
        var language = _options.Language?.Trim().ToLowerInvariant();
        return language switch
        {
            "html" => SbCodeLanguage.Html,
            "json" => SbCodeLanguage.Json,
            "xml" => SbCodeLanguage.Xml,
            "css" => SbCodeLanguage.Css,
            "js" or "javascript" => SbCodeLanguage.JavaScript,
            "ts" or "typescript" => SbCodeLanguage.TypeScript,
            "md" or "markdown" => SbCodeLanguage.Markdown,
            "scriban" => SbCodeLanguage.Scriban,
            _ => SbCodeLanguage.PlainText
        };
    }

    private decimal GetDecimalValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return 0;
        }

        if (value is decimal d)
        {
            return d;
        }

        if (value is double dbl)
        {
            return (decimal)dbl;
        }

        if (value is int i)
        {
            return i;
        }

        return decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    private async Task SetDecimalValueAsync(decimal value)
    {
        Values[Field.Name] = value;
        _textValues["value"] = value.ToString(CultureInfo.InvariantCulture);
        await ValuesChanged.InvokeAsync(Values);
    }

    private decimal? GetDecimalMin() => _options.Min;
    private decimal? GetDecimalMax() => _options.Max;
    private decimal? GetDecimalStep() => _options.Step;

    private decimal GetRangeDecimal(string key)
    {
        var s = ReadRangeField(key);
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    private async Task SetRangeDecimalAsync(string key, decimal value)
    {
        WriteRangeField(key, value.ToString(CultureInfo.InvariantCulture));
        await ValuesChanged.InvokeAsync(Values);
    }

    private string GetTriStateValue()
    {
        if (!Values.TryGetValue(Field.Name, out var value) || value == null)
        {
            return string.Empty;
        }

        if (value is bool b)
        {
            return b ? "true" : "false";
        }

        return bool.TryParse(value.ToString(), out var parsed) ? (parsed ? "true" : "false") : string.Empty;
    }

    private async Task SetTriStateValueAsync(string? value)
    {
        Values[Field.Name] = value switch
        {
            "true" => true,
            "false" => false,
            _ => null
        };

        _textValues["value"] = value;
        await ValuesChanged.InvokeAsync(Values);
    }
}
