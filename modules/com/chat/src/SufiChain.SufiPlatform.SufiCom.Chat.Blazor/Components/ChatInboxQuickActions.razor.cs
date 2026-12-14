using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

/// <summary>
/// Compose menu for new DM, group, and assistant chats in the conversation list header.
/// </summary>
public partial class ChatInboxQuickActions : ChatComponentBase
{
    [Parameter]
    public bool CanCreateDirectMessages { get; set; }

    [Parameter]
    public bool CanCreateGroups { get; set; }

    [Parameter]
    public bool ShowStartAiChat { get; set; }

    [Parameter]
    public string? AssistantUnavailableMessageKey { get; set; }

    [Parameter]
    public EventCallback OnNewDirectMessage { get; set; }

    [Parameter]
    public EventCallback OnNewGroup { get; set; }

    [Parameter]
    public EventCallback OnStartAiChat { get; set; }

    [Parameter]
    public EventCallback<Guid?> OnStartAssistantChat { get; set; }

    [Parameter]
    public IReadOnlyList<ChatAssistantPickerOptionDto> AssistantOptions { get; set; } = Array.Empty<ChatAssistantPickerOptionDto>();

    [Parameter]
    public string? Class { get; set; }

    protected bool _composeMenuOpen;

    protected bool HasAnyAction =>
        CanCreateDirectMessages ||
        CanCreateGroups ||
        ShowStartAiChat ||
        !string.IsNullOrWhiteSpace(AssistantUnavailableMessageKey);

    protected virtual Task StartAssistantAsync(Guid assistantId)
    {
        if (OnStartAssistantChat.HasDelegate)
        {
            return OnStartAssistantChat.InvokeAsync(assistantId);
        }

        return OnStartAiChat.InvokeAsync();
    }
}
