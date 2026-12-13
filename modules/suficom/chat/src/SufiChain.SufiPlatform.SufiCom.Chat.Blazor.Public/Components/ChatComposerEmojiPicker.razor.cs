using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatComposerEmojiPicker : ChatPublicComponentBase, IAsyncDisposable
{
    [Inject]
    protected ChatComposerJsInterop ComposerJs { get; set; } = default!;

    [Parameter]
    public ElementReference ShellRef { get; set; }

    [Parameter]
    public EventCallback<string> OnEmojiSelected { get; set; }

    private ElementReference _anchorRef;
    private ElementReference _popoverRef;
    private DotNetObjectReference<ChatComposerEmojiPicker>? _dotNetRef;
    private bool _isOpen;
    private bool _disposed;
    private bool _clickAwayRegistered;

    private static readonly string[] _emojis =
    [
        "😀", "😁", "😂", "🤣", "😊", "😍", "😘", "😎", "🤔", "👍",
        "🙏", "👏", "🔥", "✅", "❤️", "🎉", "😢", "😡", "🙌", "💡"
    ];

    protected async Task ToggleAsync()
    {
        _isOpen = !_isOpen;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task SelectAsync(string emoji)
    {
        _isOpen = false;
        await OnEmojiSelected.InvokeAsync(emoji);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        if (firstRender)
        {
            _dotNetRef = DotNetObjectReference.Create(this);
        }

        await UpdatePopoverAsync();
    }

    private async Task UpdatePopoverAsync()
    {
        if (_disposed)
        {
            return;
        }

        if (!_isOpen)
        {
            if (_clickAwayRegistered)
            {
                _clickAwayRegistered = false;
                await ComposerJs.UnregisterPopoverClickAwayAsync(_anchorRef);
            }

            return;
        }

        await ComposerJs.PositionOverlayPopoverAsync(_anchorRef, _popoverRef, ShellRef, "anchor");
        if (_dotNetRef != null && !_clickAwayRegistered)
        {
            await ComposerJs.RegisterPopoverClickAwayAsync(_anchorRef, _dotNetRef);
            _clickAwayRegistered = true;
        }
    }

    [JSInvokable]
    public Task OnPopoverClickAway()
    {
        if (_disposed || !_isOpen)
        {
            return Task.CompletedTask;
        }

        _isOpen = false;
        return InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _clickAwayRegistered = false;
        try
        {
            await ComposerJs.UnregisterPopoverClickAwayAsync(_anchorRef);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        _dotNetRef?.Dispose();
        _dotNetRef = null;
    }
}
