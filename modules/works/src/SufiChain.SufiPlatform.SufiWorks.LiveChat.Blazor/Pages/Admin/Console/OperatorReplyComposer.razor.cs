using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Admin.Console;

public partial class OperatorReplyComposer
{
    private readonly object _typingReceiver = new();
    private EventCallback<string> _shellTyping;

    [Parameter]
    public bool CanReply { get; set; }

    [Parameter]
    public Guid SessionKey { get; set; }

    [Parameter]
    public Guid ChatSessionId { get; set; }

    [Parameter]
    public string DraftMessage { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> DraftMessageChanged { get; set; }

    /// <summary>
    /// Keystroke notice. A <see cref="Func{T,TResult}"/> does not re-render the console
    /// the way an <see cref="EventCallback{T}"/> whose receiver is the page does.
    /// </summary>
    [Parameter]
    public Func<string, Task>? OnTyping { get; set; }

    [Parameter]
    public List<Guid> DraftAttachmentFileIds { get; set; } = new();

    [Parameter]
    public EventCallback<List<Guid>> DraftAttachmentFileIdsChanged { get; set; }

    [Parameter]
    public ChatMessageMetadataModel? DraftMetadata { get; set; }

    [Parameter]
    public EventCallback<ChatMessageMetadataModel?> DraftMetadataChanged { get; set; }

    [Parameter]
    public EventCallback<ChatComposerSendRequest> OnSend { get; set; }

    [Parameter]
    public ChatComposerCapabilitiesDto? Capabilities { get; set; }

    [Parameter]
    public RenderFragment? ComposerToolbar { get; set; }

    [Parameter]
    public bool IsInternalNote { get; set; }

    [Parameter]
    public EventCallback<bool> IsInternalNoteChanged { get; set; }

    [Parameter]
    public bool IsDisabled { get; set; }

    protected override void OnInitialized()
    {
        _shellTyping = EventCallback.Factory.Create<string>(_typingReceiver, OnShellTypingAsync);
        base.OnInitialized();
    }

    private async Task OnShellTypingAsync(string value)
    {
        DraftMessage = value ?? string.Empty;
        if (OnTyping != null)
        {
            await OnTyping(DraftMessage);
        }
    }

    private Task OnParentDraftChangedAsync(string draft)
    {
        DraftMessage = draft ?? string.Empty;
        return DraftMessageChanged.HasDelegate
            ? DraftMessageChanged.InvokeAsync(DraftMessage)
            : Task.CompletedTask;
    }
}
