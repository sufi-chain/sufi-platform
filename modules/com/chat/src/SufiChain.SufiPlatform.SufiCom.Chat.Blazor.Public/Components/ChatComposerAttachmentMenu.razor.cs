using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatComposerAttachmentMenu : ChatPublicComponentBase, IAsyncDisposable
{
    [Inject]
    protected ChatComposerJsInterop ComposerJs { get; set; } = default!;

    [Parameter]
    public ElementReference ShellRef { get; set; }

    [Parameter]
    public ChatComposerCapabilitiesDto? Capabilities { get; set; }

    [Parameter]
    public Guid? SessionId { get; set; }

    [Parameter]
    public string? PhotoInputId { get; set; }

    [Parameter]
    public string? DocumentInputId { get; set; }

    [Parameter]
    public EventCallback OnLocationRequested { get; set; }

    [Parameter]
    public bool AllowLocation { get; set; } = true;

    [Parameter]
    public bool ShowPhoto { get; set; } = true;

    [Parameter]
    public bool ShowDocument { get; set; } = true;

    private ElementReference _anchorRef;
    private ElementReference _popoverRef;
    private DotNetObjectReference<ChatComposerAttachmentMenu>? _dotNetRef;
    private bool _isOpen;
    private bool _disposed;
    private bool _clickAwayRegistered;
    private bool _popoverReady;

    protected async Task ToggleMenuAsync()
    {
        _isOpen = !_isOpen;
        if (_isOpen)
        {
            _popoverReady = false;
        }
        Logger.LogDebug("[ChatComposer] AttachmentMenu ToggleMenuAsync — isOpen={IsOpen} (photoInputId={PhotoId}, documentInputId={DocId})", _isOpen, PhotoInputId, DocumentInputId);
        await InvokeAsync(StateHasChanged);
    }

    protected async Task CloseMenuAsync()
    {
        Logger.LogDebug("[ChatComposer] AttachmentMenu CloseMenuAsync (file label clicked → native file dialog should open)");
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task SelectLocationAsync()
    {
        Logger.LogDebug("[ChatComposer] AttachmentMenu SelectLocationAsync");
        _isOpen = false;
        await OnLocationRequested.InvokeAsync();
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

        if (_isOpen && !_popoverReady)
        {
            _popoverReady = true;
            await InvokeAsync(StateHasChanged);
            return;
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
            _popoverReady = false;
            if (_clickAwayRegistered)
            {
                _clickAwayRegistered = false;
                await ComposerJs.UnregisterPopoverClickAwayAsync(_anchorRef);
            }

            return;
        }

        if (_anchorRef.Context == null || _popoverRef.Context == null)
        {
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
