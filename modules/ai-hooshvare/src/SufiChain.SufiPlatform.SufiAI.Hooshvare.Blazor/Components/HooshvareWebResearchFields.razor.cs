using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

public partial class HooshvareWebResearchFields
{
    public const string WebResearchSettingsUrl = "/panel/admin/settings?section=web-research";
    public const int MaxResultsMin = 1;
    public const int MaxResultsMax = 10;
    public const int MaxPagesMin = 0;
    public const int MaxPagesMax = 5;

    [Parameter, EditorRequired] public HooshvareRuntimeOptions Options { get; set; } = new();
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback Changed { get; set; }

    /// <summary>Raised when a limit's text stops (true) or starts (false) being a whole number.</summary>
    [Parameter] public EventCallback<bool> UnparseableChanged { get; set; }

    private HooshvareRuntimeOptions? _boundOptions;
    private string? _resultsText;
    private string? _pagesText;
    private bool _resultsUnparseable;
    private bool _pagesUnparseable;

    /// <summary>True when the limits are empty or whole numbers inside their ranges.</summary>
    public static bool HasValidLimits(HooshvareRuntimeOptions options) =>
        !options.UseWebSearch
        || (options.WebSearchMaxResults is null or (>= MaxResultsMin and <= MaxResultsMax)
            && options.WebSearchMaxPagesToFetch is null or (>= MaxPagesMin and <= MaxPagesMax));

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(_boundOptions, Options))
        {
            _boundOptions = Options;
            _resultsText = Options.WebSearchMaxResults?.ToString(CultureInfo.InvariantCulture);
            _pagesText = Options.WebSearchMaxPagesToFetch?.ToString(CultureInfo.InvariantCulture);
            _resultsUnparseable = _pagesUnparseable = false;
        }
    }

    private string? ResultsError => RangeError(_resultsUnparseable, Options.WebSearchMaxResults, MaxResultsMin, MaxResultsMax);
    private string? PagesError => RangeError(_pagesUnparseable, Options.WebSearchMaxPagesToFetch, MaxPagesMin, MaxPagesMax);

    private string? RangeError(bool unparseable, int? value, int min, int max) =>
        unparseable || value is { } v && (v < min || v > max)
            ? L["Hooshvare:NumberOutOfRange", min, max].Value
            : null;

    private Task OnEnabledChanged(bool value) { Options.UseWebSearch = value; return Changed.InvokeAsync(); }

    private async Task OnResultsTextChanged(string? text)
    {
        _resultsText = text;
        _resultsUnparseable = !TryParseOptionalWholeNumber(text, out var value);
        if (!_resultsUnparseable)
        {
            Options.WebSearchMaxResults = value;
        }

        await NotifyAsync();
    }

    private async Task OnPagesTextChanged(string? text)
    {
        _pagesText = text;
        _pagesUnparseable = !TryParseOptionalWholeNumber(text, out var value);
        if (!_pagesUnparseable)
        {
            Options.WebSearchMaxPagesToFetch = value;
        }

        await NotifyAsync();
    }

    private async Task NotifyAsync()
    {
        await UnparseableChanged.InvokeAsync(_resultsUnparseable || _pagesUnparseable);
        await Changed.InvokeAsync();
    }

    /// <summary>Empty is valid (null = platform default). Accepts Latin, Persian and Arabic digits.</summary>
    public static bool TryParseOptionalWholeNumber(string? text, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var normalized = new StringBuilder(text.Length);
        foreach (var c in text.Trim())
        {
            normalized.Append(c switch
            {
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                _ => c
            });
        }

        if (int.TryParse(normalized.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }

        return false;
    }
}
