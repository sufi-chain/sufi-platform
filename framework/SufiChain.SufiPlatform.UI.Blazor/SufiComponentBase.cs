using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Components.Navigation;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Blazor.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Localization;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Notifications;
using SufiChain.SufiPlatform.UI.Progression;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.UI.Blazor;

/// <summary>
/// Base class for Blazor components in the Sufi Platform.
/// Provides common services, loading state management, and exception handling.
/// </summary>
public abstract class SufiComponentBase : OwningComponentBase, IHandleEvent
{
    private readonly CancellationTokenSource _cts = new();
    private volatile bool _isDisposed;
    private bool _isInteractive;
    private static readonly CancellationToken DisposedCancellationToken = new(canceled: true);

    /// <summary>
    /// Gets a cancellation token that is cancelled when the component is disposed.
    /// Use this token for async operations to properly cancel them on navigation.
    /// After dispose the token stays readable and is cancelled. It does not throw
    /// <see cref="ObjectDisposedException"/> when the circuit is already torn down.
    /// </summary>
    protected CancellationToken ComponentCancellationToken
    {
        get
        {
            if (_isDisposed)
            {
                return DisposedCancellationToken;
            }

            try
            {
                return _cts.Token;
            }
            catch (ObjectDisposedException)
            {
                return DisposedCancellationToken;
            }
        }
    }

    /// <summary>
    /// Cancels and disposes a token source. A second call, or a source that is already
    /// disposed, does not throw. Circuit teardown can dispose a component more than once.
    /// </summary>
    protected static void DisposeCancellationSource(CancellationTokenSource? source)
    {
        if (source is null)
        {
            return;
        }

        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            source.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    /// <summary>
    /// Async form of <see cref="DisposeCancellationSource"/>.
    /// </summary>
    protected static async ValueTask DisposeCancellationSourceAsync(CancellationTokenSource? source)
    {
        if (source is null)
        {
            return;
        }

        try
        {
            await source.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            source.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    /// <summary>
    /// Gets whether the component has been disposed.
    /// </summary>
    protected new bool IsDisposed => _isDisposed;

    /// <summary>
    /// Gets whether the component is in interactive mode (after first render).
    /// JavaScript interop is only available when this is true.
    /// Use this to defer JS-dependent operations until after prerendering.
    /// </summary>
    protected bool IsInteractive => _isInteractive;

    // ====== LAZY SERVICE REFERENCES ======
    private IStringLocalizerFactory? _stringLocalizerFactory;
    private IStringLocalizer? _localizer;
    private ILogger? _logger;
    private IAuthorizationService? _authorizationService;
    private ICurrentUserAccessor? _currentUser;
    private ICurrentTenant? _currentTenant;
    private IUiMessageService? _messageService;
    private IUiNotificationService? _notificationService;
    private IAlertManager? _alertManager;
    private IBlockUiService? _blockUiService;
    private IUiPageProgressService? _pageProgressService;
    private IUserExceptionInformer? _userExceptionInformer;

    /// <summary>
    /// Member names from the last quiet save that failed validation.
    /// Fields read this cascade and set <c>aria-invalid</c>.
    /// </summary>
    protected SbSaveFieldErrorSet SaveFieldErrors { get; private set; } = SbSaveFieldErrorSet.Empty;

    /// <summary>
    /// Set by <see cref="SbSettingsLayout"/> so a validation message can be appended to the save-failed alert.
    /// </summary>
    [CascadingParameter]
    private SbSettingsSaveNotice? SettingsSaveNotice { get; set; }

    // ====== LOCALIZATION ======

    /// <summary>
    /// The localization resource type. Set this in derived component constructors.
    /// </summary>
    protected Type? LocalizationResource { get; set; }

    /// <summary>
    /// Gets the string localizer factory.
    /// </summary>
    protected IStringLocalizerFactory StringLocalizerFactory =>
        LazyGetRequiredService(ref _stringLocalizerFactory);

    /// <summary>
    /// Gets the string localizer for the component's localization resource.
    /// Defaults to SufiFrameworkResource if no LocalizationResource is set.
    /// </summary>
    protected IStringLocalizer L
    {
        get
        {
            if (_localizer != null)
            {
                return _localizer;
            }

            if (_isDisposed)
            {
                return DisposedStringLocalizer.Instance;
            }

            try
            {
                _localizer = LocalizationResource != null
                    ? StringLocalizerFactory.Create(LocalizationResource)
                    : StringLocalizerFactory.Create(typeof(SufiFrameworkResource));
                return _localizer;
            }
            catch (Exception exception) when (IsIgnorableLifetimeException(exception))
            {
                _isDisposed = true;
                return DisposedStringLocalizer.Instance;
            }
        }
    }

    // ====== LOGGING ======

    /// <summary>
    /// Gets a logger for this component type.
    /// </summary>
    protected ILogger Logger
    {
        get
        {
            if (_logger != null)
            {
                return _logger;
            }

            if (_isDisposed)
            {
                return NullLogger.Instance;
            }

            try
            {
                var loggerFactory = ScopedServices.GetService<ILoggerFactory>();
                _logger = loggerFactory?.CreateLogger(GetType()) ?? NullLogger.Instance;
            }
            catch (Exception exception) when (IsIgnorableLifetimeException(exception))
            {
                return NullLogger.Instance;
            }

            return _logger;
        }
    }

    // ====== AUTHORIZATION ======

    /// <summary>
    /// Gets the authorization service.
    /// </summary>
    protected IAuthorizationService AuthorizationService =>
        LazyGetRequiredService(ref _authorizationService);

    /// <summary>
    /// Checks whether the current user is granted the permission (uses ABP's authorization integration).
    /// </summary>
    protected virtual Task<bool> IsGrantedAsync(string permissionName) =>
        AuthorizationService.IsGrantedAsync(permissionName);

    /// <summary>
    /// Checks whether the current user is granted any of the permissions.
    /// </summary>
    protected virtual Task<bool> IsGrantedAnyAsync(string permissionName) =>
        AuthorizationService.IsGrantedAnyAsync(permissionName);

    // ====== CURRENT USER & TENANT ======

    /// <summary>
    /// Gets the current user accessor.
    /// </summary>
    protected ICurrentUserAccessor CurrentUser =>
        LazyGetRequiredService(ref _currentUser);

    /// <summary>
    /// Gets the current tenant accessor.
    /// </summary>
    protected ICurrentTenant CurrentTenant =>
        LazyGetRequiredService(ref _currentTenant);

    // ====== UI SERVICES ======

    /// <summary>
    /// Gets the UI message service for showing dialogs and confirmations.
    /// </summary>
    protected IUiMessageService Message =>
        LazyGetRequiredService(ref _messageService);

    /// <summary>
    /// Gets the UI notification service for showing toasts.
    /// </summary>
    protected IUiNotificationService Notify =>
        LazyGetRequiredService(ref _notificationService);

    /// <summary>
    /// Gets the alert manager for page-level alerts.
    /// </summary>
    protected IAlertManager AlertManager =>
        LazyGetRequiredService(ref _alertManager);

    /// <summary>
    /// Gets the block UI service for blocking UI during long operations.
    /// </summary>
    protected IBlockUiService BlockUi =>
        LazyGetRequiredService(ref _blockUiService);

    /// <summary>
    /// Gets the page progress service for showing page-level progress indicators.
    /// </summary>
    protected IUiPageProgressService PageProgress =>
        LazyGetRequiredService(ref _pageProgressService);

    // ====== EXCEPTION HANDLING ======
    // Async errors (backend, validation, AbpRemoteCallException, etc.) flow through
    // ExecuteWithLoadingAsync → HandleErrorAsync → UserExceptionInformer (ABP-style message dialog).
    // Render/event exceptions that are NOT caught go to ErrorBoundary (blocking full-screen modal).
    // These two paths are complementary; UserExceptionInformer is not superseded by ErrorBoundary.

    /// <summary>
    /// Gets the user exception informer for displaying errors to users.
    /// </summary>
    protected IUserExceptionInformer UserExceptionInformer =>
        LazyGetRequiredService(ref _userExceptionInformer);

    /// <summary>
    /// Handles an exception by informing the user.
    /// Override this method to customize exception handling.
    /// During prerendering, errors are only logged (not shown to user via JS).
    /// </summary>
    protected virtual async Task HandleErrorAsync(Exception exception)
    {
        if (IsIgnorableLifetimeException(exception))
        {
            return;
        }

        try
        {
            Logger.LogException(exception);
        }
        catch (Exception logException) when (IsIgnorableLifetimeException(logException))
        {
        }

        // During prerendering, we can only log - JS interop is not available.
        // A failure while showing the dialog must not escape and tear down the circuit.
        if (!_isInteractive)
        {
            try
            {
                Logger.LogWarning(
                    "Exception occurred during prerendering and cannot be shown to user: {Message}",
                    exception.Message);
            }
            catch (Exception logException) when (IsIgnorableLifetimeException(logException))
            {
            }

            return;
        }

        try
        {
            await UserExceptionInformer.InformAsync(new UserExceptionInformerContext(exception));
        }
        catch (Exception informException) when (IsIgnorableLifetimeException(informException) ||
                                                informException is JSException or JSDisconnectedException)
        {
        }
        catch (Exception informException)
        {
            try
            {
                Logger.LogWarning(informException, "Could not show the error dialog.");
            }
            catch (Exception logException) when (IsIgnorableLifetimeException(logException))
            {
            }
        }
    }

    // ====== LOADING STATE MANAGEMENT ======

    /// <summary>
    /// Simple loading flag for single operation scenarios.
    /// </summary>
    protected bool IsLoading { get; set; }

    /// <summary>
    /// Concurrent dictionary for tracking multiple loading operations.
    /// Use different keys for different operations (e.g., "save", "delete", "load").
    /// </summary>
    protected ConcurrentDictionary<string, bool> LoadingStates { get; } = new();

    /// <summary>
    /// Checks if a specific operation is currently loading.
    /// </summary>
    protected bool IsOperationLoading(string operationKey) =>
        LoadingStates.TryGetValue(operationKey, out var loading) && loading;

    /// <summary>
    /// Checks if any operation is currently loading.
    /// </summary>
    protected bool IsAnyOperationLoading => !LoadingStates.IsEmpty;

    /// <summary>
    /// Set by the host tenant-settings page. Group components load and save in their own
    /// <see cref="ExecuteWithLoadingAsync(Func{Task}, string, LoadingBehavior)"/> after render,
    /// so the tenant change has to be cascaded onto those calls.
    /// </summary>
    [CascadingParameter]
    private SettingsTenantScope? CascadedSettingsTenant { get; set; }

    /// <summary>
    /// Enters <see cref="ICurrentTenant.Change(Guid?, string?)"/> when a settings page cascaded
    /// a different tenant. Host setting rows stay unchanged: application services write the
    /// changed tenant via tenant-or-global helpers, and a non-null id does not call global set.
    /// </summary>
    private IDisposable? EnterCascadedSettingsTenant()
    {
        if (CascadedSettingsTenant == null || CurrentTenant.Id == CascadedSettingsTenant.TenantId)
        {
            return null;
        }

        return CurrentTenant.Change(CascadedSettingsTenant.TenantId);
    }

    /// <summary>
    /// Executes an async action with loading state management.
    /// Handles exceptions, cancellations, and StateHasChanged automatically.
    /// </summary>
    /// <param name="action">The async action to execute.</param>
    /// <param name="operationKey">A unique key to identify this operation.</param>
    /// <param name="loadingBehavior">The UI loading behavior (BlockUi blocks the page, PageProgress shows a progress bar, None for no UI feedback).</param>
    protected virtual async Task ExecuteWithLoadingAsync(
        Func<Task> action,
        string operationKey = "default",
        LoadingBehavior loadingBehavior = LoadingBehavior.None)
    {
        if (_isDisposed)
        {
            return;
        }

        try
        {
            LoadingStates[operationKey] = true;
            await StartLoadingUiAsync(loadingBehavior);
            await InvokeStateHasChangedSafeAsync();

            using (EnterCascadedSettingsTenant())
            {
                await action();
            }
        }
        catch (OperationCanceledException)
        {
            // User navigated away or request was intentionally cancelled - expected behavior
        }
        catch (HttpRequestException ex) when (ex.InnerException is OperationCanceledException or TaskCanceledException)
        {
            // Remote HTTP call was cancelled - expected when user navigates away
        }
        catch (ObjectDisposedException)
        {
            // Component was disposed during async operation - expected when user navigates away
        }
        catch (Exception ex)
        {
            if (!_isDisposed)
            {
                await HandleErrorAsync(ex);
            }
        }
        finally
        {
            await StopLoadingUiAsync(loadingBehavior);
            LoadingStates.TryRemove(operationKey, out _);
            await InvokeStateHasChangedSafeAsync();
        }
    }

    /// <summary>
    /// Executes an async function with loading state management and returns the result.
    /// Handles exceptions, cancellations, and StateHasChanged automatically.
    /// </summary>
    /// <typeparam name="T">The return type.</typeparam>
    /// <param name="action">The async function to execute.</param>
    /// <param name="operationKey">A unique key to identify this operation.</param>
    /// <param name="loadingBehavior">The UI loading behavior (BlockUi blocks the page, PageProgress shows a progress bar, None for no UI feedback).</param>
    /// <returns>The result of the action, or default if cancelled.</returns>
    protected virtual async Task<T?> ExecuteWithLoadingAsync<T>(
        Func<Task<T>> action,
        string operationKey = "default",
        LoadingBehavior loadingBehavior = LoadingBehavior.None)
    {
        if (_isDisposed)
        {
            return default;
        }

        try
        {
            LoadingStates[operationKey] = true;
            await StartLoadingUiAsync(loadingBehavior);
            await InvokeStateHasChangedSafeAsync();

            using (EnterCascadedSettingsTenant())
            {
                return await action();
            }
        }
        catch (OperationCanceledException)
        {
            // User navigated away or request was intentionally cancelled - expected behavior
            return default;
        }
        catch (HttpRequestException ex) when (ex.InnerException is OperationCanceledException or TaskCanceledException)
        {
            // Remote HTTP call was cancelled - expected when user navigates away
            return default;
        }
        catch (ObjectDisposedException)
        {
            // Component was disposed during async operation - expected when user navigates away
            return default;
        }
        catch (Exception ex)
        {
            if (!_isDisposed)
            {
                await HandleErrorAsync(ex);
            }

            // Match the non-generic overload: errors are informed to the user, not
            // rethrown as unhandled render exceptions (especially during prerender).
            return default;
        }
        finally
        {
            await StopLoadingUiAsync(loadingBehavior);
            LoadingStates.TryRemove(operationKey, out _);
            await InvokeStateHasChangedSafeAsync();
        }
    }

    /// <summary>
    /// Saves one settings section without the error dialog.
    /// A failure is logged and returns false. Validation member names are stored for
    /// <c>aria-invalid</c> and their messages are shown on the field and in the save alert.
    /// The layout clears the shared notice before the save. This method does not clear it,
    /// so a later sibling in the same save leaves a message that was already recorded.
    /// The modal save path keeps <see cref="ExecuteWithLoadingAsync(Func{Task}, string, LoadingBehavior)"/>.
    /// </summary>
    protected async Task<bool> TrySaveQuietlyAsync(Func<Task> save, string operationKey)
    {
        if (_isDisposed)
        {
            return false;
        }

        SaveFieldErrors = SbSaveFieldErrorSet.Empty;

        try
        {
            LoadingStates[operationKey] = true;
            await InvokeStateHasChangedSafeAsync();

            using (EnterCascadedSettingsTenant())
            {
                await save();
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (HttpRequestException ex) when (ex.InnerException is OperationCanceledException or TaskCanceledException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
        catch (Exception ex)
        {
            if (!_isDisposed)
            {
                try
                {
                    Logger.LogException(ex);
                }
                catch (Exception logException) when (IsIgnorableLifetimeException(logException))
                {
                }

                var details = ReadValidationDetails(ex);
                if (details.Count > 0)
                {
                    SaveFieldErrors = new SbSaveFieldErrorSet(details);
                    var messages = details
                        .Select(detail => detail.Message)
                        .Where(message => !string.IsNullOrWhiteSpace(message))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                    if (messages.Count > 0 && SettingsSaveNotice != null)
                    {
                        SettingsSaveNotice.Detail = string.Join(" ", messages);
                    }
                }
            }

            return false;
        }
        finally
        {
            LoadingStates.TryRemove(operationKey, out _);
            await InvokeStateHasChangedSafeAsync();
        }
    }

    /// <summary>
    /// Clears field errors left by <see cref="TrySaveQuietlyAsync"/>.
    /// </summary>
    protected void ClearSaveFieldErrors()
    {
        SaveFieldErrors = SbSaveFieldErrorSet.Empty;
    }

    private static List<(string Member, string? Message)> ReadValidationDetails(Exception exception)
    {
        var details = new List<(string Member, string? Message)>();
        var current = exception;
        while (current != null)
        {
            if (string.Equals(current.GetType().Name, "AbpValidationException", StringComparison.Ordinal))
            {
                var errors = current.GetType().GetProperty("ValidationErrors")?.GetValue(current) as IEnumerable;
                if (errors != null)
                {
                    foreach (var error in errors)
                    {
                        if (error == null)
                        {
                            continue;
                        }

                        var message = error.GetType().GetProperty("ErrorMessage")?.GetValue(error) as string;
                        if (error.GetType().GetProperty("MemberNames")?.GetValue(error) is not IEnumerable members)
                        {
                            if (!string.IsNullOrWhiteSpace(message))
                            {
                                details.Add((string.Empty, message));
                            }

                            continue;
                        }

                        var named = false;
                        foreach (var member in members)
                        {
                            if (member is string name && !string.IsNullOrWhiteSpace(name))
                            {
                                details.Add((name, message));
                                named = true;
                            }
                        }

                        if (!named && !string.IsNullOrWhiteSpace(message))
                        {
                            details.Add((string.Empty, message));
                        }
                    }
                }
            }

            current = current.InnerException;
        }

        return details;
    }

    /// <summary>
    /// Starts the loading UI based on the specified behavior.
    /// </summary>
    private async Task StartLoadingUiAsync(LoadingBehavior behavior)
    {
        if (!_isInteractive) return;

        try
        {
            switch (behavior)
            {
                case LoadingBehavior.BlockUi:
                    await BlockUi.BlockAsync(busy: true);
                    break;
                case LoadingBehavior.PageProgress:
                    await PageProgress.ShowIndeterminateAsync();
                    break;
                case LoadingBehavior.None:
                    // No UI feedback
                    break;
            }
        }
        catch
        {
            // Ignore UI errors during loading state changes
        }
    }

    /// <summary>
    /// Stops the loading UI based on the specified behavior.
    /// </summary>
    private async Task StopLoadingUiAsync(LoadingBehavior behavior)
    {
        if (!_isInteractive) return;

        try
        {
            switch (behavior)
            {
                case LoadingBehavior.BlockUi:
                    await BlockUi.UnblockAsync();
                    break;
                case LoadingBehavior.PageProgress:
                    await PageProgress.HideAsync();
                    break;
                case LoadingBehavior.None:
                    // No UI feedback
                    break;
            }
        }
        catch
        {
            // Ignore UI errors during loading state changes
        }
    }

    // ====== LAZY SERVICE RESOLUTION ======

    /// <summary>
    /// Lazily gets a required service from the scoped service provider.
    /// </summary>
    protected T LazyGetRequiredService<T>(ref T? reference) where T : class
    {
        if (reference != null)
        {
            return reference;
        }

        if (_isDisposed)
        {
            throw new OperationCanceledException();
        }

        try
        {
            return reference ??= ScopedServices.GetRequiredService<T>();
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
            _isDisposed = true;
            throw new OperationCanceledException();
        }
    }

    /// <summary>
    /// Lazily gets an optional service from the scoped service provider.
    /// </summary>
    protected T? LazyGetService<T>(ref T? reference) where T : class
    {
        if (reference != null)
        {
            return reference;
        }

        if (_isDisposed)
        {
            return null;
        }

        try
        {
            reference = ScopedServices.GetService<T>();
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
            _isDisposed = true;
            return null;
        }

        return reference;
    }

    /// <summary>
    /// True when Autofac/OwningComponentBase already tore down the scope
    /// (prerender HTTP request ended, user navigated away, or the circuit disposed).
    /// </summary>
    protected static bool IsIgnorableLifetimeException(Exception exception)
    {
        switch (exception)
        {
            case ObjectDisposedException:
            case OperationCanceledException:
                return true;
            case HttpRequestException http
                when http.InnerException is OperationCanceledException or TaskCanceledException:
                return true;
            case AggregateException aggregate:
                return aggregate.InnerExceptions.Any(IsIgnorableLifetimeException);
            default:
                return exception.InnerException != null
                    && IsIgnorableLifetimeException(exception.InnerException);
        }
    }

    // ====== LIFECYCLE ======

    /// <summary>
    /// Wraps parameter assignment and <see cref="Microsoft.AspNetCore.Components.ComponentBase.OnInitializedAsync"/> so a disposed
    /// Autofac scope during prerender teardown or fast navigation is not an error page.
    /// </summary>
    public override async Task SetParametersAsync(ParameterView parameters)
    {
        try
        {
            await base.SetParametersAsync(parameters);
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
        }
    }

    /// <summary>
    /// Called after each render. Sets IsInteractive to true on first render.
    /// Override this to perform post-render operations that require JS interop.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            if (firstRender)
            {
                _isInteractive = true;
            }

            await base.OnAfterRenderAsync(firstRender);
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
        }
    }

    async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
    {
        try
        {
            await InvokeAsync(() => HandleEventCoreAsync(callback, arg));
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
        }
    }

    private async Task HandleEventCoreAsync(EventCallbackWorkItem callback, object? arg)
    {
        var task = callback.InvokeAsync(arg);
        var shouldAwaitTask = !task.IsCompletedSuccessfully && !task.IsCanceled;

        if (!_isDisposed)
        {
            StateHasChanged();
        }

        if (!shouldAwaitTask)
        {
            return;
        }

        try
        {
            await task;
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
            return;
        }

        if (!_isDisposed)
        {
            await InvokeStateHasChangedSafeAsync();
        }
    }

    // ====== SAFE UI UPDATES ======

    /// <summary>
    /// Safely notifies the renderer that state changed.
    /// Never awaits a new dispatcher turn from inside an existing one — doing so during
    /// <c>OnInitializedAsync</c> / loading helpers can deadlock the Blazor Server circuit
    /// (UI frozen until a full page reload).
    /// </summary>
    protected Task InvokeStateHasChangedSafeAsync()
    {
        if (_isDisposed)
        {
            return Task.CompletedTask;
        }

        try
        {
            var invokeTask = InvokeAsync(() =>
            {
                if (!_isDisposed)
                {
                    StateHasChanged();
                }
            });

            // Inline completion (already on the renderer sync context) is safe to observe.
            if (invokeTask.IsCompleted)
            {
                return invokeTask.IsFaulted
                    ? Task.FromException(invokeTask.Exception!.InnerException ?? invokeTask.Exception)
                    : Task.CompletedTask;
            }

            // Queued on another turn — do not block this turn waiting for it.
            _ = invokeTask.ContinueWith(
                static t => _ = t.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            return Task.CompletedTask;
        }
        catch (ObjectDisposedException)
        {
            return Task.CompletedTask;
        }
    }

    // ====== DISPOSAL ======

    /// <summary>
    /// Disposes the component's resources and cancels any pending operations.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        if (disposing)
        {
            DisposeCancellationSource(_cts);
        }

        base.Dispose(disposing);
    }
}

file sealed class DisposedStringLocalizer : IStringLocalizer
{
    public static readonly DisposedStringLocalizer Instance = new();

    public LocalizedString this[string name] => new(name, name, resourceNotFound: true);

    public LocalizedString this[string name, params object[] arguments] =>
        new(name, string.Format(name, arguments), resourceNotFound: true);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        Array.Empty<LocalizedString>();
}

/// <summary>
/// Extension methods for logging.
/// </summary>
internal static class LoggerExtensions
{
    public static void LogException(this ILogger logger, Exception exception)
    {
        SufiExceptionLog.LogError(logger, exception, "An error occurred");
    }
}

/// <summary>
/// Defines the UI loading behavior during async operations.
/// </summary>
public enum LoadingBehavior
{
    /// <summary>
    /// Blocks the entire page with an overlay and busy indicator.
    /// This is the default behavior for operations that should prevent user interaction.
    /// </summary>
    BlockUi,

    /// <summary>
    /// Shows an indeterminate progress bar at the top of the page.
    /// Use for background operations where the user can still interact with the page.
    /// </summary>
    PageProgress,

    /// <summary>
    /// No global UI feedback. Only local loading state is tracked.
    /// Use when the component handles its own loading UI (e.g., inline spinners).
    /// </summary>
    None
}
