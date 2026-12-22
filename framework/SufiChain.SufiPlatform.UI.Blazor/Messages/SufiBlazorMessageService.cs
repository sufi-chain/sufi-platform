using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using SufiChain.SufiPlatform.UI.Blazor.Circuit;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.Notifications;

namespace SufiChain.SufiPlatform.UI.Blazor.Messages;

/// <summary>
/// Implementation of IUiMessageService that communicates with SbMessageHost component.
/// </summary>
public class SufiBlazorMessageService : IUiMessageService
{
    /// <summary>
    /// Handler key used when no Blazor Server circuit id is available, such as WebAssembly.
    /// </summary>
    public const string FallbackCircuitKey = "__sufi_no_circuit__";

    private readonly ConcurrentDictionary<string, CircuitHandlers> _handlersByCircuitId = new();
    private readonly ConcurrentDictionary<string, List<MessageRequest>> _pendingMessagesByCircuit = new();
    private readonly ILogger<SufiBlazorMessageService>? _logger;
    private readonly IBlazorCircuitIdAccessor? _circuitIdAccessor;
    private readonly IUiNotificationService? _notifications;

    public SufiBlazorMessageService(
        ILogger<SufiBlazorMessageService>? logger = null,
        IBlazorCircuitIdAccessor? circuitIdAccessor = null,
        IUiNotificationService? notifications = null)
    {
        _logger = logger;
        _circuitIdAccessor = circuitIdAccessor;
        _notifications = notifications;
    }

    /// <summary>
    /// Registers the confirm dialog handler (called by SufiOverlayHost).
    /// </summary>
    public void RegisterConfirmHandler(Func<ConfirmRequest, Task<bool>> handler)
    {
        var circuitId = ResolveHandlerKey();
        var handlers = _handlersByCircuitId.GetOrAdd(circuitId, _ => new CircuitHandlers());
        handlers.ConfirmHandler = handler;
        _logger?.LogInformation("Registered confirm handler for circuit {CircuitId}", circuitId);
    }

    /// <summary>
    /// Registers the message dialog handler (called by SufiOverlayHost).
    /// </summary>
    public void RegisterMessageHandler(Func<MessageRequest, Task> handler)
    {
        var circuitId = ResolveHandlerKey();
        var handlers = _handlersByCircuitId.GetOrAdd(circuitId, _ => new CircuitHandlers());
        handlers.MessageHandler = handler;
        
        _logger?.LogInformation("Registered message handler for circuit {CircuitId}", circuitId);

        DrainPendingMessages(circuitId, handler);
        if (!string.Equals(circuitId, FallbackCircuitKey, StringComparison.Ordinal))
        {
            DrainPendingMessages(FallbackCircuitKey, handler);
        }
    }

    /// <summary>
    /// Unregisters handlers for a circuit (called when SufiOverlayHost is disposed).
    /// </summary>
    public void UnregisterHandlers(string circuitId)
    {
        _handlersByCircuitId.TryRemove(circuitId, out _);
        _pendingMessagesByCircuit.TryRemove(circuitId, out _);
        _logger?.LogInformation("Unregistered handlers for circuit {CircuitId}", circuitId);
    }

    public async Task<bool> ConfirmAsync(string message, string? title = null, Action<UiMessageOptions>? options = null)
    {
        var circuitId = ResolveHandlerKey();
        if (!_handlersByCircuitId.TryGetValue(circuitId, out var handlers) || handlers.ConfirmHandler == null)
        {
            // Fallback: no handler registered, return false
            _logger?.LogWarning("Confirm handler not available for circuit {CircuitId}", circuitId);
            return false;
        }

        var opts = new UiMessageOptions();
        options?.Invoke(opts);

        var request = new ConfirmRequest
        {
            Message = message,
            Title = title,
            ConfirmButtonText = opts.ConfirmButtonText,
            CancelButtonText = opts.CancelButtonText,
            CloseOnBackdropClick = opts.CloseOnBackdropClick
        };

        return await handlers.ConfirmHandler(request);
    }

    public async Task InfoAsync(string message, string? title = null, Action<UiMessageOptions>? options = null)
    {
        await ShowMessageAsync(UiMessageType.Info, message, title, options);
    }

    public async Task WarnAsync(string message, string? title = null, Action<UiMessageOptions>? options = null)
    {
        await ShowMessageAsync(UiMessageType.Warning, message, title, options);
    }

    public async Task ErrorAsync(string message, string? title = null, Action<UiMessageOptions>? options = null)
    {
        await ShowMessageAsync(UiMessageType.Error, message, title, options);
    }

    public async Task SuccessAsync(string message, string? title = null, Action<UiMessageOptions>? options = null)
    {
        var opts = new UiMessageOptions();
        options?.Invoke(opts);
        if (!opts.Blocking && _notifications != null)
        {
            await _notifications.SuccessAsync(message, title);
            return;
        }

        await ShowMessageAsync(UiMessageType.Success, message, title, options);
    }

    private async Task ShowMessageAsync(UiMessageType type, string message, string? title, Action<UiMessageOptions>? options)
    {
        var opts = new UiMessageOptions();
        options?.Invoke(opts);
        
        var circuitId = ResolveHandlerKey();
        if (!_handlersByCircuitId.TryGetValue(circuitId, out var handlers) || handlers.MessageHandler == null)
        {
            // Queue the message until handler is registered (happens during layout initialization)
            _logger?.LogWarning("Message handler not available for circuit {CircuitId}. Queueing message: {Type} - {Message}", circuitId, type, message);

            var messageRequest = new MessageRequest { Type = type, Message = message, Title = title, OkButtonText = opts.OkButtonText };
            _pendingMessagesByCircuit.AddOrUpdate(
                circuitId,
                _ => new List<MessageRequest> { messageRequest },
                (_, list) =>
                {
                    lock (list)
                    {
                        list.Add(messageRequest);
                    }

                    return list;
                });
            return;
        }

        var request = new MessageRequest
        {
            Type = type,
            Message = message,
            Title = title,
            OkButtonText = opts.OkButtonText
        };

        await handlers.MessageHandler(request);
    }

    private string ResolveHandlerKey()
    {
        var circuitId = _circuitIdAccessor?.CurrentCircuitId;
        return string.IsNullOrEmpty(circuitId) ? FallbackCircuitKey : circuitId;
    }

    private void DrainPendingMessages(string circuitId, Func<MessageRequest, Task> handler)
    {
        if (!_pendingMessagesByCircuit.TryRemove(circuitId, out var pendingMessages))
        {
            return;
        }

        _logger?.LogInformation("Processing {Count} pending messages for circuit {CircuitId}", pendingMessages.Count, circuitId);
        foreach (var msg in pendingMessages)
        {
            _ = handler(msg);
        }
    }

    public Task Success(LocalizedString localizedString)
    {
        return SuccessAsync(localizedString.Value);
    }
}

/// <summary>
/// Holds handlers for a specific circuit.
/// </summary>
internal class CircuitHandlers
{
    public Func<ConfirmRequest, Task<bool>>? ConfirmHandler { get; set; }
    public Func<MessageRequest, Task>? MessageHandler { get; set; }
}

/// <summary>
/// Request for a confirmation dialog.
/// </summary>
public class ConfirmRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? ConfirmButtonText { get; set; }
    public string? CancelButtonText { get; set; }
    public bool CloseOnBackdropClick { get; set; }
}

/// <summary>
/// Request for a message dialog.
/// </summary>
public class MessageRequest
{
    public UiMessageType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? OkButtonText { get; set; }
}
