using System;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

public sealed class ChatComposerGeolocationResult
{
    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double? AccuracyMeters { get; set; }
}

public sealed class ChatComposerVoiceRecordingResult
{
    public string Base64 { get; set; } = string.Empty;

    public string MimeType { get; set; } = "audio/webm";

    public long Size { get; set; }
}

public sealed class ChatComposerVoicePreviewResult
{
    public string ObjectUrl { get; set; } = string.Empty;

    public string MimeType { get; set; } = "audio/webm";

    public long Size { get; set; }

    public int DurationSeconds { get; set; }
}

public sealed class BrowserFilePayload
{
    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string Base64 { get; set; } = string.Empty;
}

public class ChatComposerJsInterop : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<ChatComposerJsInterop> _logger;
    private IJSObjectReference? _module;
    private bool _disposed;

    public ChatComposerJsInterop(IJSRuntime jsRuntime, ILogger<ChatComposerJsInterop> logger)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    public async Task<BrowserFilePayload[]> ReadInputFilesAsync(ElementReference element)
    {
        _logger.LogDebug("[ChatComposer] ReadInputFilesAsync invoked");

        var files = await TryInvokeAsync<BrowserFilePayload[]>("readInputFiles", element);
        if (files == null)
        {
            _logger.LogWarning("[ChatComposer] ReadInputFilesAsync aborted — JS module not available");
            return Array.Empty<BrowserFilePayload>();
        }

        _logger.LogDebug("[ChatComposer] ReadInputFilesAsync returned {Count} file(s)", files.Length);
        return files;
    }

    public async Task<ChatComposerGeolocationResult> GetGeolocationAsync()
    {
        _logger.LogDebug("[ChatComposer] GetGeolocationAsync invoked");

        var result = await TryInvokeRequiredAsync<ChatComposerGeolocationResult>("getGeolocation");
        _logger.LogDebug("[ChatComposer] GetGeolocationAsync returned lat={Lat} lng={Lng}", result.Latitude, result.Longitude);
        return result;
    }

    public async Task StartVoiceRecordingAsync()
    {
        _logger.LogDebug("[ChatComposer] StartVoiceRecordingAsync invoked");

        await TryInvokeRequiredVoidAsync("startVoiceRecording");
        _logger.LogDebug("[ChatComposer] StartVoiceRecordingAsync — JS startVoiceRecording completed");
    }

    public async Task<ChatComposerVoicePreviewResult> StopVoiceRecordingAsync()
    {
        _logger.LogDebug("[ChatComposer] StopVoiceRecordingAsync invoked");

        var result = await TryInvokeRequiredAsync<ChatComposerVoicePreviewResult>("stopVoiceRecording");
        _logger.LogDebug(
            "[ChatComposer] StopVoiceRecordingAsync returned size={Size} mime={Mime} duration={Duration}s",
            result.Size,
            result.MimeType,
            result.DurationSeconds);
        return result;
    }

    public Task CancelVoiceRecordingAsync()
        => TryInvokeVoidAsync("cancelVoiceRecording");

    public Task PlayVoicePreviewAsync()
        => TryInvokeVoidAsync("playVoicePreview");

    public Task PauseVoicePreviewAsync()
        => TryInvokeVoidAsync("pauseVoicePreview");

    public Task DiscardVoicePreviewAsync()
        => TryInvokeVoidAsync("discardVoicePreview");

    public Task<ChatComposerVoiceRecordingResult> ReadVoicePreviewAsync()
        => TryInvokeRequiredAsync<ChatComposerVoiceRecordingResult>("readVoicePreview");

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
            // Circuit disconnected, cleanup not needed
        }
        catch (TaskCanceledException)
        {
            // Cancellation during disposal is fine
        }
        catch (ObjectDisposedException)
        {
            // The JS object was already disposed by the circuit.
        }
        catch (InvalidOperationException)
        {
            // Static rendering, cleanup not needed
        }
    }

    // Static web asset served by the RCL at _content/{PackageId}/js/chat-composer.js
    // (matches the FileManager module convention of placing JS under wwwroot/js/).
    // Bump the version suffix whenever chat-composer.js changes so browsers do not
    // serve a stale cached ES module.
    private const string ModuleUrl =
        "./_content/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/js/chat-composer.js?v=chat-composer-v2";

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
            _logger.LogDebug("[ChatComposer] Importing JS module from {ModuleUrl}", ModuleUrl);
            _module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import", ModuleUrl);
            _logger.LogDebug("[ChatComposer] JS module imported successfully");
            return _module;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("JavaScript interop calls cannot be issued"))
        {
            // Component is in static prerender phase, JS not available yet. Retry on next call.
            _logger.LogDebug("[ChatComposer] JS module import skipped — static prerender phase (will retry)");
            return null;
        }
        catch (JSDisconnectedException)
        {
            // Circuit disconnected; nothing to do.
            _logger.LogWarning("[ChatComposer] JS module import aborted — circuit disconnected");
            return null;
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("[ChatComposer] JS module import skipped — runtime already disposed");
            return null;
        }
        catch (Exception ex)
        {
            // Surface real import failures (e.g. 404 on the static asset) instead of hiding them.
            _logger.LogError(ex, "[ChatComposer] JS module import FAILED from {ModuleUrl}", ModuleUrl);
            throw;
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
            _logger.LogDebug("[ChatComposer] {Identifier} skipped because the JS module was disposed", identifier);
        }
        catch (JSDisconnectedException)
        {
            _logger.LogDebug("[ChatComposer] {Identifier} skipped because the circuit disconnected", identifier);
        }
        catch (TaskCanceledException)
        {
            _logger.LogDebug("[ChatComposer] {Identifier} canceled", identifier);
        }
        catch (JSException ex)
        {
            _logger.LogWarning(ex, "[ChatComposer] {Identifier} failed in the browser and was ignored", identifier);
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
            _logger.LogDebug("[ChatComposer] {Identifier} skipped because the JS module was disposed", identifier);
            return default;
        }
        catch (JSDisconnectedException)
        {
            _logger.LogDebug("[ChatComposer] {Identifier} skipped because the circuit disconnected", identifier);
            return default;
        }
        catch (TaskCanceledException)
        {
            _logger.LogDebug("[ChatComposer] {Identifier} canceled", identifier);
            return default;
        }
    }

    private async Task<T> TryInvokeRequiredAsync<T>(string identifier, params object?[] args)
    {
        var result = await TryInvokeAsync<T>(identifier, args);
        if (result == null)
        {
            throw new InvalidOperationException("JavaScript module not available. Component may not be interactive yet.");
        }

        return result;
    }

    private async Task TryInvokeRequiredVoidAsync(string identifier, params object?[] args)
    {
        if (_disposed || await TryEnsureModuleAsync() == null)
        {
            throw new InvalidOperationException("JavaScript module not available. Component may not be interactive yet.");
        }

        await TryInvokeVoidAsync(identifier, args);
        if (_disposed)
        {
            throw new InvalidOperationException("JavaScript module not available. Component may not be interactive yet.");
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
            _logger.LogDebug("[ChatComposer] {Identifier} skipped because JS interop was disposed", identifier);
        }
        catch (JSDisconnectedException)
        {
            // Circuit disconnected
        }
        catch (TaskCanceledException)
        {
        }
        catch (InvalidOperationException)
        {
            // Static rendering
        }
    }
}
