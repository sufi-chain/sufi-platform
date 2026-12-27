using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Composer;

public partial class TicketComposerAttachmentMenu
{
    [Inject]
    protected TicketingComposerJsInterop ComposerJs { get; set; } = default!;

    [Parameter]
    public ElementReference ShellRef { get; set; }

    [Parameter]
    public string? PhotoInputId { get; set; }

    [Parameter]
    public string? DocumentInputId { get; set; }

    [Parameter]
    public bool AllowFiles { get; set; } = true;

    [Parameter]
    public bool AllowLocation { get; set; } = true;

    [Parameter]
    public EventCallback OnLocationRequested { get; set; }

    private ElementReference _anchorRef;
    private ElementReference _popoverRef;
    private DotNetObjectReference<TicketComposerAttachmentMenu>? _dotNetRef;
    private bool _isOpen;
    private bool _disposed;

    protected async Task ToggleMenuAsync()
    {
        _isOpen = !_isOpen;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task CloseMenuAsync()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task SelectLocationAsync()
    {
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
            await ComposerJs.UnregisterPopoverClickAwayAsync(_anchorRef);
            return;
        }

        await ComposerJs.PositionOverlayPopoverAsync(_anchorRef, _popoverRef, ShellRef, "anchor");
        if (_dotNetRef != null)
        {
            await ComposerJs.RegisterPopoverClickAwayAsync(_anchorRef, _dotNetRef);
        }
    }

    [JSInvokable]
    public async Task OnPopoverClickAway()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await ComposerJs.UnregisterPopoverClickAwayAsync(_anchorRef);
        _dotNetRef?.Dispose();
    }
}
