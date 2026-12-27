using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;

public sealed class TicketingBrowserFilePayload
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Base64 { get; set; } = string.Empty;
}

public class TicketingComposerJsInterop : IAsyncDisposable
{
    private const string ModuleUrl =
        "./_content/SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor/js/ticketing-composer.js?v=ticketing-composer-v1";

    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<TicketingComposerJsInterop> _logger;
    private IJSObjectReference? _module;
    private bool _disposed;

    public TicketingComposerJsInterop(IJSRuntime jsRuntime, ILogger<TicketingComposerJsInterop> logger)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    public async Task<TicketingBrowserFilePayload[]> ReadInputFilesAsync(ElementReference element)
    {
        var files = await TryInvokeAsync<TicketingBrowserFilePayload[]>("readInputFiles", element);
        return files ?? Array.Empty<TicketingBrowserFilePayload>();
    }

    public Task PositionOverlayPopoverAsync(
        ElementReference anchor,
        ElementReference popover,
        ElementReference shell,
        string mode)
        => TryInvokeVoidAsync("positionOverlayPopover", anchor, popover, shell, mode);

    public Task RegisterPopoverClickAwayAsync<T>(ElementReference anchor, DotNetObjectReference<T> dotNetRef)
        where T : class
        => TryInvokeRuntimeVoidAsync("SufiBlazor.clickAway.register", anchor, dotNetRef, "OnPopoverClickAway");

    public Task UnregisterPopoverClickAwayAsync(ElementReference anchor)
        => TryInvokeRuntimeVoidAsync("SufiBlazor.clickAway.unregister", anchor);

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        var module = _module;
        _module = null;
        if (module == null)
        {
            return;
        }

        try
        {
            await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        catch (TaskCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task<IJSObjectReference?> TryEnsureModuleAsync()
    {
        if (_disposed)
        {
            return null;
        }

        if (_module != null)
        {
            return _module;
        }

        try
        {
            _module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import", ModuleUrl);
            return _module;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("JavaScript interop calls cannot be issued"))
        {
            _logger.LogDebug("Ticketing composer JS skipped — static prerender");
            return null;
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    private async Task TryInvokeVoidAsync(string identifier, params object?[] args)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync(identifier, args);
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("Ticketing composer {Identifier} skipped — JS module disposed", identifier);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (TaskCanceledException)
        {
        }
    }

    private async Task<T?> TryInvokeAsync<T>(string identifier, params object?[] args)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return default;
        }

        try
        {
            return await module.InvokeAsync<T>(identifier, args);
        }
        catch (ObjectDisposedException)
        {
            return default;
        }
        catch (JSDisconnectedException)
        {
            return default;
        }
        catch (TaskCanceledException)
        {
            return default;
        }
    }

    private async Task TryInvokeRuntimeVoidAsync(string identifier, params object?[] args)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            await _jsRuntime.InvokeVoidAsync(identifier, args);
        }
        catch (ObjectDisposedException)
        {
        }
        catch (JSDisconnectedException)
        {
        }
        catch (TaskCanceledException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }
}
