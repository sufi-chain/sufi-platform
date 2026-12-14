using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// JS interop for the chat message timeline's auto-scroll behavior.
/// Loads the <c>chat-message-timeline.js</c> static web asset (RCL _content)
/// and exposes typed scroll methods. Mirrors the <see cref="ChatComposerJsInterop"/>
/// convention: lazy import, cache-bust query, graceful prerender/disconnect handling.
/// </summary>
public class ChatMessageTimelineJsInterop : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<ChatMessageTimelineJsInterop> _logger;
    private IJSObjectReference? _module;
    private bool _disposed;

    public ChatMessageTimelineJsInterop(IJSRuntime jsRuntime, ILogger<ChatMessageTimelineJsInterop> logger)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    /// <summary>
    /// Installs stick-to-bottom MutationObserver so tall AI/markdown growth stays pinned
    /// while the user remains near the bottom.
    /// </summary>
    public async Task EnsureAutoScrollAsync(ElementReference element, int thresholdPx = 140)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync("ensureAutoScroll", element, thresholdPx);
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] EnsureAutoScroll skipped — JS module disposed");
        }
        catch (JSDisconnectedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] EnsureAutoScroll aborted — circuit disconnected");
        }
        catch (TaskCanceledException)
        {
            _logger.LogDebug("[ChatMessageTimeline] EnsureAutoScroll canceled (navigation/dispose)");
        }
    }

    public async Task DisposeAutoScrollAsync(ElementReference element)
    {
        if (_disposed || _module == null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("disposeAutoScroll", element);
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
    }

    /// <summary>
    /// Forces the timeline to the newest message. Used on initial load and after a
    /// history reload so the conversation always opens at the end.
    /// </summary>
    public async Task ScrollToBottomAsync(ElementReference element)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync("scrollToBottom", element);
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottom skipped — JS module disposed");
        }
        catch (JSDisconnectedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottom aborted — circuit disconnected");
        }
        catch (TaskCanceledException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottom canceled (navigation/dispose)");
        }
    }

    /// <summary>
    /// Scrolls to the newest message only when the user is already near the bottom,
    /// so reading history is not interrupted by incoming messages.
    /// </summary>
    /// <param name="element">Timeline container to inspect and scroll.</param>
    /// <param name="thresholdPx">Distance from the bottom that still counts as near.</param>
    /// <param name="previousScrollHeight">
    /// Scroll height from the previous render. Used to ignore growth already applied
    /// by the new message when deciding whether the user was near the bottom.
    /// </param>
    public async Task ScrollToBottomIfNearAsync(
        ElementReference element,
        int thresholdPx = 120,
        double? previousScrollHeight = null)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync("scrollToBottomIfNear", element, thresholdPx, previousScrollHeight);
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottomIfNear skipped — JS module disposed");
        }
        catch (JSDisconnectedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottomIfNear aborted — circuit disconnected");
        }
        catch (TaskCanceledException)
        {
            _logger.LogDebug("[ChatMessageTimeline] ScrollToBottomIfNear canceled (navigation/dispose)");
        }
    }

    public async Task<ChatMessageTimelineScrollMetrics> GetScrollMetricsAsync(ElementReference element)
    {
        var module = await TryEnsureModuleAsync();
        if (module == null)
        {
            return new ChatMessageTimelineScrollMetrics();
        }

        try
        {
            return await module.InvokeAsync<ChatMessageTimelineScrollMetrics>("getScrollMetrics", element)
                   ?? new ChatMessageTimelineScrollMetrics();
        }
        catch (ObjectDisposedException)
        {
            return new ChatMessageTimelineScrollMetrics();
        }
        catch (JSDisconnectedException)
        {
            return new ChatMessageTimelineScrollMetrics();
        }
        catch (TaskCanceledException)
        {
            return new ChatMessageTimelineScrollMetrics();
        }
    }

    // Root-absolute. A relative "./_content/..." import is resolved against the page URL, so a
    // panel route such as /panel/chat requests /panel/_content/... and the module 404s.
    // The unhashed path is what MapStaticAssets still serves. Bump the query when the file changes.
    public const string ModuleUrl =
        "/_content/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/js/chat-message-timeline.js?v=chat-message-timeline-v3";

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
            _logger.LogDebug("[ChatMessageTimeline] Importing JS module from {ModuleUrl}", ModuleUrl);
            _module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import", ModuleUrl);
            _logger.LogDebug("[ChatMessageTimeline] JS module imported successfully");
            return _module;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("JavaScript interop calls cannot be issued"))
        {
            // Component is in static prerender phase, JS not available yet. Retry on next call.
            _logger.LogDebug("[ChatMessageTimeline] JS module import skipped — static prerender phase (will retry)");
            return null;
        }
        catch (JSDisconnectedException)
        {
            _logger.LogWarning("[ChatMessageTimeline] JS module import aborted — circuit disconnected");
            return null;
        }
        catch (ObjectDisposedException)
        {
            _logger.LogDebug("[ChatMessageTimeline] JS module import skipped — runtime already disposed");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ChatMessageTimeline] JS module import FAILED from {ModuleUrl}", ModuleUrl);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_module != null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch
            {
                // Module may already be invalid if the circuit is gone.
            }

            _module = null;
        }
    }
}

public sealed class ChatMessageTimelineScrollMetrics
{
    public double ScrollHeight { get; set; }

    public double ScrollTop { get; set; }

    public double ClientHeight { get; set; }

    public double DistanceFromBottom { get; set; }
}
