using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;



public partial class HooshvareShortcutPromptsEditor : AIHooshvareComponentBase

{

    [Parameter]

    public string? Value { get; set; }



    [Parameter]

    public EventCallback<string?> ValueChanged { get; set; }



    [Parameter]

    public bool ReadOnly { get; set; }



    private readonly Dictionary<string, string> _cultureTexts = new(StringComparer.OrdinalIgnoreCase);

    private bool _isSeededKeys;

    private string? _resourceName;

    private IReadOnlyList<string> _seededKeys = Array.Empty<string>();

    private string? _lastValue;



    protected override void OnParametersSet()

    {

        if (string.Equals(_lastValue, Value, StringComparison.Ordinal))

        {

            return;

        }



        _lastValue = Value;

        LoadDocument(Value);

    }



    private void LoadDocument(string? json)

    {

        _cultureTexts.Clear();

        _isSeededKeys = false;

        _resourceName = null;

        _seededKeys = Array.Empty<string>();



        var document = HooshvareShortcutPromptsDocument.TryParse(json);

        if (document == null)

        {

            return;

        }



        if (document.Version >= HooshvareShortcutPromptsDocument.CurrentVersion

            && document.Keys.Count > 0)

        {

            _isSeededKeys = true;

            _resourceName = document.ResourceName;

            _seededKeys = document.Keys.ToList();

            return;

        }



        foreach (var culture in HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures)

        {

            if (document.Cultures.TryGetValue(culture, out var prompts) && prompts.Count > 0)

            {

                _cultureTexts[culture] = string.Join(Environment.NewLine, prompts);

            }

        }

    }



    /// <summary>Display order for the culture boxes: current UI language first, then fa, en, ar, es (G-156).</summary>
    public static readonly string[] DisplayOrder = ["fa", "en", "ar", "es"];

    public static IReadOnlyList<string> OrderedCultures(string? uiCulture)
    {
        var supported = HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures;
        var ordered = DisplayOrder.Where(culture => supported.Contains(culture, StringComparer.OrdinalIgnoreCase))
            .Concat(supported.Where(culture => !DisplayOrder.Contains(culture, StringComparer.OrdinalIgnoreCase)))
            .ToList();
        var current = ordered.FirstOrDefault(culture => string.Equals(culture, uiCulture, StringComparison.OrdinalIgnoreCase));
        if (current != null)
        {
            ordered.Remove(current);
            ordered.Insert(0, current);
        }

        return ordered;
    }

    public static string CultureDirection(string culture) =>
        culture is "fa" or "ar" ? "rtl" : "ltr";

    private string GetCultureText(string culture)

    {

        return _cultureTexts.TryGetValue(culture, out var text) ? text : string.Empty;

    }



    private async Task OnCultureTextChangedAsync(string culture, string? value)

    {

        if (ReadOnly || _isSeededKeys)

        {

            return;

        }



        if (string.IsNullOrWhiteSpace(value))

        {

            _cultureTexts.Remove(culture);

        }

        else

        {

            _cultureTexts[culture] = value;

        }



        var document = new HooshvareShortcutPromptsDocument

        {

            Version = 1,

            DefaultCulture = "en",

            Cultures = HooshvareLocalizedShortcutPromptsBuilder.SupportedCultures

                .Select(item => (

                    Culture: item,

                    Prompts: SplitPrompts(GetCultureText(item))))

                .Where(item => item.Prompts.Count > 0)

                .ToDictionary(

                    item => item.Culture,

                    item => item.Prompts,

                    StringComparer.OrdinalIgnoreCase)

        };



        var json = document.Cultures.Count == 0

            ? null

            : HooshvareShortcutPromptsDocument.Serialize(document);



        _lastValue = json;

        Value = json;

        await ValueChanged.InvokeAsync(json);

    }



    private static List<string> SplitPrompts(string? text)

    {

        if (string.IsNullOrWhiteSpace(text))

        {

            return [];

        }



        return text

            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)

            .Select(item => item.Trim())

            .Where(item => !string.IsNullOrWhiteSpace(item))

            .Distinct(StringComparer.Ordinal)

            .ToList();

    }

}

