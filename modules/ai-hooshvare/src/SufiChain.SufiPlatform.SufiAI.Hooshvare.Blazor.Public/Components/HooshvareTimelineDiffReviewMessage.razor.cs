using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Editors;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareTimelineDiffReviewMessage : AIHooshvarePublicComponentBase
{
    [Parameter] public string ReviewTitle { get; set; } = string.Empty;
    [Parameter] public string? StatusText { get; set; }
    [Parameter] public string? SummaryText { get; set; }
    [Parameter] public string? ReviewNote { get; set; }
    [Parameter] public bool IsExpanded { get; set; }
    [Parameter] public string OpenReviewText { get; set; } = string.Empty;
    [Parameter] public string ApplyText { get; set; } = string.Empty;
    [Parameter] public string DiscardText { get; set; } = string.Empty;
    [Parameter] public string OriginalContent { get; set; } = string.Empty;
    [Parameter] public string SuggestedContent { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> SuggestedContentChanged { get; set; }
    [Parameter] public SbCodeLanguage Language { get; set; } = SbCodeLanguage.Markdown;
    [Parameter] public EventCallback OnOpenReview { get; set; }
    [Parameter] public EventCallback OnApply { get; set; }
    [Parameter] public EventCallback OnDiscard { get; set; }

    private Task OpenReviewAsync() => OnOpenReview.InvokeAsync();
    private Task ApplyAsync() => OnApply.InvokeAsync();
    private Task DiscardAsync() => OnDiscard.InvokeAsync();

    private Task OnSuggestedChangedAsync(string value)
    {
        SuggestedContent = value;
        return SuggestedContentChanged.InvokeAsync(value);
    }
}
