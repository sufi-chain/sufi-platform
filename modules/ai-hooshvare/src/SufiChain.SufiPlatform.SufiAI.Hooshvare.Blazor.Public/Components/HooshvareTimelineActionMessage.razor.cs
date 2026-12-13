using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

/// <summary>
/// Confirmation card for an action a Hooshvare proposed (upload, image generation, style change, import...).
/// The assistant can only propose; the action runs when the user presses Confirm, so the owning page performs it
/// in <see cref="OnConfirm"/>. <see cref="Details"/> holds the action-specific content (uploader, prompt, diff).
/// </summary>
public partial class HooshvareTimelineActionMessage : AIHooshvarePublicComponentBase
{
    [Parameter] public string Title { get; set; } = string.Empty;
    [Parameter] public string? Summary { get; set; }
    [Parameter] public string? StatusText { get; set; }
    [Parameter] public SbColor StatusColor { get; set; } = SbColor.Warning;
    [Parameter] public RenderFragment? Details { get; set; }

    /// <summary>Shows the action buttons; false once the action is confirmed, rejected or expired.</summary>
    [Parameter] public bool IsPending { get; set; } = true;

    /// <summary>The decision is shown on the page preview instead of in the chat.</summary>
    [Parameter] public bool HideActions { get; set; }

    /// <summary>False until the details are complete (for example, before a file is uploaded).</summary>
    [Parameter] public bool CanConfirm { get; set; } = true;

    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ResultText { get; set; }
    [Parameter] public string? ErrorText { get; set; }
    [Parameter] public string ConfirmText { get; set; } = string.Empty;
    [Parameter] public string RejectText { get; set; } = string.Empty;
    [Parameter] public string? EditText { get; set; }
    [Parameter] public EventCallback OnConfirm { get; set; }
    [Parameter] public EventCallback OnReject { get; set; }
    [Parameter] public EventCallback OnEdit { get; set; }

    protected string StateName => IsBusy ? "busy" : IsPending ? "pending" : "resolved";

    private Task ConfirmAsync() => OnConfirm.InvokeAsync();
    private Task RejectAsync() => OnReject.InvokeAsync();
    private Task EditAsync() => OnEdit.InvokeAsync();
}
