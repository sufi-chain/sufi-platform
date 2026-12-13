using System.Globalization;

using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;



public partial class HooshvareRagRuntimeOptionsFields : AIHooshvareComponentBase

{

    [Parameter]

    public bool Disabled { get; set; }



    [Parameter]

    public string? RagTopKText { get; set; }



    [Parameter]

    public EventCallback<string?> RagTopKTextChanged { get; set; }



    [Parameter]

    public string? RagMinSimilarityText { get; set; }



    [Parameter]

    public EventCallback<string?> RagMinSimilarityTextChanged { get; set; }



    [Parameter]

    public string? RagArticleExpandMinSimilarityText { get; set; }



    [Parameter]

    public EventCallback<string?> RagArticleExpandMinSimilarityTextChanged { get; set; }



    [Parameter]

    public string? RagArticleExpandMaxResultsText { get; set; }



    [Parameter]

    public EventCallback<string?> RagArticleExpandMaxResultsTextChanged { get; set; }



    /// <summary>Selected source; chosen through <see cref="HooshvareRagSourceSelect"/> and read here only to pick the scope controls.</summary>

    [Parameter]

    public string? RagSourceName { get; set; }



    [Parameter]

    public bool RagFilterByProjectId { get; set; }



    [Parameter]

    public EventCallback<bool> RagFilterByProjectIdChanged { get; set; }



    [Parameter]

    public string? RagMetadataFiltersJson { get; set; }



    [Parameter]

    public EventCallback<string?> RagMetadataFiltersJsonChanged { get; set; }



    public static string? FormatOptional(float? value) =>

        value?.ToString(CultureInfo.InvariantCulture);



    public static string? FormatOptional(int? value) =>

        value?.ToString(CultureInfo.InvariantCulture);



    public static bool TryParseOptionalInt(string? text, out int? value)

    {

        value = null;

        if (string.IsNullOrWhiteSpace(text))

        {

            return true;

        }



        if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var invariant)

            || int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out invariant))

        {

            value = invariant;

            return true;

        }



        return false;

    }



    public static bool TryParseOptionalFloat(string? text, out float? value)

    {

        value = null;

        if (string.IsNullOrWhiteSpace(text))

        {

            return true;

        }



        var trimmed = text.Trim();

        if (float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var invariant)

            || float.TryParse(trimmed, NumberStyles.Float, CultureInfo.CurrentCulture, out invariant))

        {

            value = invariant;

            return true;

        }



        return false;

    }



    public static bool TryParseMetadataFilters(

        string? json,

        out Dictionary<string, string> filters)

    {

        return HooshvareRagRuntimeOptionsDefaults.TryParseMetadataFiltersJson(json, out filters);

    }

    private int TopKValue => OptionalIntOrDefault(RagTopKText, HooshvareRagRuntimeOptionsDefaults.DefaultTopK);

    private int ArticleExpandMaxResultsValue =>
        OptionalIntOrDefault(RagArticleExpandMaxResultsText, HooshvareRagRuntimeOptionsDefaults.ArticleExpandMaxResults);

    private Task OnTopKChanged(int value) =>
        RagTopKTextChanged.InvokeAsync(value.ToString(CultureInfo.InvariantCulture));

    private Task OnArticleExpandMaxResultsChanged(int value) =>
        RagArticleExpandMaxResultsTextChanged.InvokeAsync(value.ToString(CultureInfo.InvariantCulture));

    private static int OptionalIntOrDefault(string? text, int fallback)
    {
        return TryParseOptionalInt(text, out var value) && value is >= 1 ? value.Value : fallback;
    }

}

