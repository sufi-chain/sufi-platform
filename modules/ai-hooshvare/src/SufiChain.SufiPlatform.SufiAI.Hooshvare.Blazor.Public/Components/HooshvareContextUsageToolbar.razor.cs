using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareContextUsageToolbar : AIHooshvarePublicComponentBase
{
    private const string FreeCapacityColor = "var(--sb-color-border)";

    [Parameter]
    public HooshvareContextUsageDto? Usage { get; set; }

    [Parameter]
    public bool HideWhenEmpty { get; set; } = true;

    [Parameter]
    public EventCallback<HooshvareContextUsageDto?> UsageChanged { get; set; }

    /// <summary>
    /// Raised after chat messages for the session were soft-deleted from the panel.
    /// </summary>
    [Parameter]
    public EventCallback MessagesCleared { get; set; }

    private bool _open;
    private IReadOnlyList<double> _chartValues = Array.Empty<double>();
    private IReadOnlyList<string> _chartColors = Array.Empty<string>();
    private HooshvareContextUsageDto? _chartSource;

    private bool ShouldRenderToolbar =>
        Usage != null && (!HideWhenEmpty || Usage.UsedTokens > 0 || Usage.Segments.Count > 0);

    private string PercentText =>
        FormatPercent(Usage?.UsedPercent ?? 0) + "%";

    private string TriggerTitle =>
        Usage == null
            ? L["Hooshvare:ContextUsage"]
            : $"{L["Hooshvare:ContextUsage"]} · {FormatPercent(Usage.UsedPercent)}%";

    private string TriggerCssClass =>
        _open
            ? "hooshvare-context-usage-toolbar__trigger hooshvare-context-usage-toolbar__trigger--open"
            : "hooshvare-context-usage-toolbar__trigger";

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(_chartSource, Usage))
        {
            _chartSource = Usage;
            RebuildChartData();
        }
    }

    private void RebuildChartData()
    {
        if (Usage == null)
        {
            _chartValues = Array.Empty<double>();
            _chartColors = Array.Empty<string>();
            return;
        }

        var values = new List<double>();
        var colors = new List<string>();

        foreach (var segment in Usage.Segments.Where(item => item.EstimatedTokens > 0))
        {
            values.Add(segment.EstimatedTokens);
            colors.Add(GetSegmentColor(segment.Key));
        }

        var remaining = Math.Max(0, Usage.MaxContextTokens - Usage.UsedTokens);
        if (remaining > 0 || values.Count == 0)
        {
            // Keep a visible free-capacity track so the donut reads as "how full".
            values.Add(Math.Max(remaining, 1));
            colors.Add(FreeCapacityColor);
        }

        _chartValues = values;
        _chartColors = colors;
    }

    private static string FormatPercent(decimal percent) =>
        percent.ToString(percent >= 10 ? "0" : "0.#", CultureInfo.CurrentCulture);

    private static string GetSegmentColor(string key) => key switch
    {
        HooshvareContextSegmentKeys.SystemPrompt => "#8b8b8b",
        HooshvareContextSegmentKeys.Summary => "#5b8def",
        HooshvareContextSegmentKeys.Conversation => "#7c3aed",
        HooshvareContextSegmentKeys.RagKnowledge => "#16a34a",
        HooshvareContextSegmentKeys.McpTools => "#db2777",
        HooshvareContextSegmentKeys.DynamicTools => "#ea580c",
        HooshvareContextSegmentKeys.Metadata => "#0891b2",
        _ => "#64748b"
    };

    private async Task ToggleAsync()
    {
        _open = !_open;
        await InvokeAsync(StateHasChanged);
    }

    private Task CloseAsync()
    {
        _open = false;
        return InvokeAsync(StateHasChanged);
    }

    private async Task OnUsageChangedAsync(HooshvareContextUsageDto? usage)
    {
        Usage = usage;
        RebuildChartData();
        _chartSource = Usage;
        await UsageChanged.InvokeAsync(usage);

        if (usage == null || (HideWhenEmpty && usage.UsedTokens <= 0 && usage.Segments.Count == 0))
        {
            _open = false;
        }

        await InvokeAsync(StateHasChanged);
    }

    private Task OnMessagesClearedAsync() => MessagesCleared.InvokeAsync();
}
