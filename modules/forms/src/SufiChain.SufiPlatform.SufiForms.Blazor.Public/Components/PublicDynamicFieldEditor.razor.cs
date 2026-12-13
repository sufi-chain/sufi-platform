using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiBlazor.Utilities.DateUtils;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public.Components;

public partial class PublicDynamicFieldEditor : SufiFormsPublicComponentBase
{
    private readonly Dictionary<string, string?> _textValues = new();
    private readonly Dictionary<Guid, TagDto> _tagDtoCache = new();
    private FormFieldOptionsDto _options = new();

    [Parameter] public FormFieldDto Field { get; set; } = default!;
    [Parameter] public Dictionary<string, object?> Values { get; set; } = default!;
    [Parameter] public EventCallback<Dictionary<string, object?>> ValuesChanged { get; set; }
    [Parameter] public string TagScope { get; set; } = SufiFormsConsts.DefaultTagScope;

    protected override void OnParametersSet()
    {
        _options = FormFieldOptionsJson.Parse(Field.OptionsJson);
        _textValues["value"] = ReadStringValue();
    }

    private string? ReadStringValue()
    {
        if (Values.TryGetValue(Field.Name, out var value))
        {
            return value?.ToString();
        }

        return null;
    }

    private string? GetTextValue() => _textValues.GetValueOrDefault("value");

    private Expression<Func<string?>> GetTextValueExpression()
    {
        if (!_textValues.ContainsKey("value"))
        {
            _textValues["value"] = null;
        }

        return () => _textValues["value"];
    }

    private async Task SetTextValueAsync(string? value)
    {
        _textValues["value"] = value;
        Values[Field.Name] = value;
        await ValuesChanged.InvokeAsync(Values);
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
        var options = FormFieldOptionsJson.Parse(Field.OptionsJson);
        return options.Options
            .Where(o => !string.IsNullOrWhiteSpace(o.Key))
            .Select(o => (o.Key, string.IsNullOrWhiteSpace(o.Label) ? o.Key : o.Label))
            .ToList();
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

    private string? GetPlaceholder(string? fallback = null) =>
        string.IsNullOrWhiteSpace(_options.Placeholder) ? fallback : _options.Placeholder;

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
