using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

public partial class HooshvareDiffReviewActions : AIHooshvareComponentBase
{
    [Parameter] public bool RequiresDiffReview { get; set; }

    [Parameter] public string? SuggestedContent { get; set; }

    [Parameter] public EventCallback OnOpenReview { get; set; }
}
