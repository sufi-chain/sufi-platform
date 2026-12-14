using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Hosting;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Permissions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.Dashboard.Blazor;

/// <summary>
/// Logic for the main panel dashboard page: loads the current user's shortcut
/// widgets (any authenticated user; menu-permission filtered) and, when
/// <see cref="DashboardPermissions.Dashboard.View"/> is granted, authorized
/// per-module stats (cached).
/// </summary>
public class DashboardPageBase : DashboardComponentBase
{
    private IHostEnvironment? _hostEnvironment;

    private CancellationTokenSource? _statsLoadCancellation;

    private Guid? _statsUserId;

    private bool _authHooked;

    [Inject] protected IDashboardAppService DashboardApp { get; set; } = default!;
    [Inject] protected IDashboardShortcutAppService ShortcutApp { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected AuthenticationStateProvider AuthenticationState { get; set; } = default!;

    protected DashboardStatsDto? Stats;
    protected List<DashboardShortcutDto> Shortcuts = new();
    protected List<AvailableShortcutDto> AvailableShortcuts = new();

    protected DashboardDateRange DateRange = DashboardDateRange.Last30Days;

    protected bool IsManageOpen;
    protected bool CanViewDashboard;
    protected bool ShortcutsLoaded;
    protected bool IsShortcutMutationBusy;
    protected string ShortcutSearchQuery = string.Empty;
    protected ErrorBoundary? StatsErrorBoundary;

    protected bool IsLoadingStats => IsOperationLoading("load");

    /// <summary>
    /// False until a stats load finishes. The first paint therefore shows the skeleton,
    /// and the empty state appears only after that load returned no modules.
    /// </summary>
    protected bool StatsLoadFinished;
    protected bool IsLoadingShortcuts => IsOperationLoading("shortcut");

    /// <summary>True until the first shortcuts fetch finishes — keeps the empty state from flashing.</summary>
    protected bool ShowShortcutsLoading => !ShortcutsLoaded;

    /// <summary>
    /// Richest cards first so the masonry columns pack without large mid-grid holes.
    /// </summary>
    protected IReadOnlyList<ModuleStatsDto> OrderedModules =>
        Stats == null
            ? Array.Empty<ModuleStatsDto>()
            : Stats.Modules
                .OrderByDescending(GetModuleVisualWeight)
                .ThenBy(m => m.DisplayNameKey, StringComparer.OrdinalIgnoreCase)
                .ToList();

    protected IReadOnlyList<AvailableShortcutDto> FilteredAvailableShortcuts
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ShortcutSearchQuery))
            {
                return AvailableShortcuts;
            }

            var q = ShortcutSearchQuery.Trim();
            return AvailableShortcuts
                .Where(i =>
                    (!string.IsNullOrEmpty(i.DisplayName) &&
                     i.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.MenuKey) &&
                     i.MenuKey.Contains(q, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.Url) &&
                     i.Url.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
    }

    private const string LoadKey = "load";
    private const string ShortcutKey = "shortcut";

    protected List<DateRangeOption> DateRangeOptions => new()
    {
        new(DashboardDateRange.Today, L["Dashboard:RangeToday"]),
        new(DashboardDateRange.Last7Days, L["Dashboard:Range7Days"]),
        new(DashboardDateRange.Last30Days, L["Dashboard:Range30Days"]),
        new(DashboardDateRange.Last90Days, L["Dashboard:Range90Days"])
    };

    private bool IsProductionEnvironment()
    {
        IHostEnvironment? environment = _hostEnvironment;
        _hostEnvironment = LazyGetRequiredService<IHostEnvironment>(ref environment);
        return _hostEnvironment.IsProduction();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (!_authHooked)
        {
            AuthenticationState.AuthenticationStateChanged += OnAuthenticationStateChanged;
            _authHooked = true;
        }

        var title = L["Dashboard:Title"].Value;
        PageLayout.Title = title;
        PageLayout.BreadcrumbItems.Clear();
        PageLayout.BreadcrumbItems.Add(new BreadcrumbItem(title));
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Load after the interactive circuit is up. Prerender OnInitializedAsync often
        // runs without the circuit auth principal, which makes authorized app-service
        // calls throw AbpAuthorizationException even when the admin role has grants.
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
        {
            return;
        }

        // Shortcuts must not wait on Dashboard.View (or a hung permission check).
        // Start them immediately; stats still need the grant.
        var shortcutsTask = LoadShortcutsAsync();
        CanViewDashboard = await IsGrantedAsync(DashboardPermissions.Dashboard.View);

        // Check if we're in production environment and skip stats entirely
        if (IsProductionEnvironment())
        {
            // In production, do not load any stats - only show shortcuts
            CanViewDashboard = false;
            await shortcutsTask;

            if (ComponentCancellationToken.IsCancellationRequested || IsDisposed)
            {
                return;
            }
            await InvokeStateHasChangedSafeAsync();
            return;
        }

        if (ComponentCancellationToken.IsCancellationRequested || IsDisposed)
        {
            return;
        }

        // Paint the shortcuts skeleton before awaiting the first load.
        await InvokeStateHasChangedSafeAsync();
        if (CanViewDashboard)
        {
            await Task.WhenAll(LoadStatsAsync(), shortcutsTask);
        }
        else
        {
            await shortcutsTask;
        }

        if (ComponentCancellationToken.IsCancellationRequested || IsDisposed)
        {
            return;
        }
        await InvokeStateHasChangedSafeAsync();
    }

    protected async Task LoadAllAsync()
    {
        if (IsProductionEnvironment())
        {
            await LoadShortcutsAsync(); // Only load shortcuts in production
            return;
        }

        if (CanViewDashboard)
        {
            await Task.WhenAll(LoadStatsAsync(), LoadShortcutsAsync());
            return;
        }

        await LoadShortcutsAsync();
    }

    protected async Task LoadStatsAsync()
    {
        if (IsProductionEnvironment())
        {
            return; // Skip stats loading entirely in production
        }

        if (!CanViewDashboard || IsDisposed)
        {
            Stats = null;
            return;
        }

        if (_statsUserId != CurrentUser.Id)
        {
            Stats = null;
            _statsUserId = CurrentUser.Id;
        }

        var cancellation = ReplaceStatsLoadCancellation();
        var cancellationToken = cancellation.Token;
        var range = DateRange;

        try
        {
            var stats = await ExecuteWithLoadingAsync(
                () => DashboardApp.GetAsync(
                    new GetDashboardInput { Range = range },
                    cancellationToken),
                LoadKey);

            if (!cancellationToken.IsCancellationRequested && !IsDisposed && range == DateRange)
            {
                Stats = stats;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A superseded range request or navigation is expected.
        }
        catch (Exception ex)
        {
            // Stats are optional: keep the dashboard shell and shortcuts usable when
            // an individual stats provider fails.
            Stats = null;
            await HandleErrorAsync(ex);
            StatsErrorBoundary?.Recover();
        }
        finally
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                StatsLoadFinished = true;
                await InvokeStateHasChangedSafeAsync();
            }
        }
    }

    protected async Task LoadShortcutsAsync()
    {
        try
        {
            Shortcuts = await ExecuteWithLoadingAsync(
                () => DashboardShortcutClientLoad.LoadOrEmptyAsync(
                    async ct =>
                    {
                        List<DashboardShortcutDto>? rows = await ShortcutApp.GetMyShortcutsAsync(ct);
                        return rows;
                    },
                    ComponentCancellationToken),
                ShortcutKey) ?? Shortcuts;
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            // Navigation/disposal is expected.
        }
        catch (Exception ex)
        {
            Shortcuts = [];
            await HandleErrorAsync(ex);
        }
        finally
        {
            if (!IsDisposed)
            {
                ShortcutsLoaded = true;
                await InvokeStateHasChangedSafeAsync();
            }
        }
    }

    protected async Task OnDateRangeChanged(DashboardDateRange value)
    {
        if (value == DateRange)
        {
            return;
        }

        DateRange = value;
        await LoadStatsAsync();
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        _ = InvokeAsync(async () =>
        {
            if (IsDisposed)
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

            // A new sign-in must not keep the previous user's cards in component state.
            Stats = null;
            StatsLoadFinished = false;
            Shortcuts = new();
            ShortcutsLoaded = false;
            _statsUserId = null;

            var shortcutsTask = LoadShortcutsAsync();
            CanViewDashboard = !IsProductionEnvironment()
                && await IsGrantedAsync(DashboardPermissions.Dashboard.View);
            if (!CanViewDashboard)
            {
                Stats = null;
                await shortcutsTask;
            }
            else
            {
                await Task.WhenAll(LoadStatsAsync(), shortcutsTask);
            }

            await InvokeStateHasChangedSafeAsync();
        });
    }

    private CancellationTokenSource ReplaceStatsLoadCancellation()
    {
        var replacement = CancellationTokenSource.CreateLinkedTokenSource(ComponentCancellationToken);
        var previous = Interlocked.Exchange(ref _statsLoadCancellation, replacement);
        DisposeCancellationSource(previous);

        return replacement;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_authHooked)
            {
                AuthenticationState.AuthenticationStateChanged -= OnAuthenticationStateChanged;
                _authHooked = false;
            }

            var cancellation = Interlocked.Exchange(ref _statsLoadCancellation, null);
            DisposeCancellationSource(cancellation);
        }

        base.Dispose(disposing);
    }

    protected async Task OpenManageAsync()
    {
        ShortcutSearchQuery = string.Empty;
        try
        {
            AvailableShortcuts = await ShortcutApp.GetAvailableAsync(ComponentCancellationToken) ?? new();
            IsManageOpen = true;
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            // Navigation/disposal is expected.
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    protected async Task TogglePinAsync(AvailableShortcutDto item, bool pinned)
    {
        if (IsShortcutMutationBusy || item.IsPinned == pinned)
        {
            return;
        }

        var previousPinned = item.IsPinned;
        item.IsPinned = pinned;

        IsShortcutMutationBusy = true;
        await InvokeStateHasChangedSafeAsync();
        try
        {
            if (pinned)
            {
                await ShortcutApp.AddShortcutAsync(
                    new AddShortcutInput { MenuKey = item.MenuKey },
                    ComponentCancellationToken);
            }
            else
            {
                await ShortcutApp.RemoveShortcutAsync(
                    new RemoveShortcutInput { MenuKey = item.MenuKey },
                    ComponentCancellationToken);
            }

            await RefreshShortcutsQuietAsync();
            await RefreshAvailableShortcutsQuietAsync();
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            item.IsPinned = previousPinned;
        }
        catch (Exception ex)
        {
            item.IsPinned = previousPinned;
            await HandleErrorAsync(ex);
            await RefreshShortcutsQuietAsync();
            await RefreshAvailableShortcutsQuietAsync();
        }
        finally
        {
            IsShortcutMutationBusy = false;
            await InvokeStateHasChangedSafeAsync();
        }
    }

    protected async Task MoveUpAsync(DashboardShortcutDto? shortcut)
    {
        if (shortcut == null || IsShortcutMutationBusy)
        {
            return;
        }

        var ordered = Shortcuts.Select(s => s.MenuKey).ToList();
        var idx = ordered.IndexOf(shortcut.MenuKey);
        if (idx <= 0)
        {
            return;
        }

        (ordered[idx - 1], ordered[idx]) = (ordered[idx], ordered[idx - 1]);
        await MutateShortcutsAsync(() =>
            ShortcutApp.ReorderShortcutsAsync(
                new ReorderShortcutsInput { OrderedMenuKeys = ordered },
                ComponentCancellationToken));
    }

    protected async Task MoveDownAsync(DashboardShortcutDto? shortcut)
    {
        if (shortcut == null || IsShortcutMutationBusy)
        {
            return;
        }

        var ordered = Shortcuts.Select(s => s.MenuKey).ToList();
        var idx = ordered.IndexOf(shortcut.MenuKey);
        if (idx < 0 || idx >= ordered.Count - 1)
        {
            return;
        }

        (ordered[idx + 1], ordered[idx]) = (ordered[idx], ordered[idx + 1]);
        await MutateShortcutsAsync(() =>
            ShortcutApp.ReorderShortcutsAsync(
                new ReorderShortcutsInput { OrderedMenuKeys = ordered },
                ComponentCancellationToken));
    }

    private async Task MutateShortcutsAsync(Func<Task> action)
    {
        if (IsShortcutMutationBusy)
        {
            return;
        }

        IsShortcutMutationBusy = true;
        await InvokeStateHasChangedSafeAsync();
        try
        {
            await action();
            await RefreshShortcutsQuietAsync();
            if (IsManageOpen)
            {
                await RefreshAvailableShortcutsQuietAsync();
            }
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            // Navigation/disposal is expected.
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
            await RefreshShortcutsQuietAsync();
            if (IsManageOpen)
            {
                await RefreshAvailableShortcutsQuietAsync();
            }
        }
        finally
        {
            IsShortcutMutationBusy = false;
            await InvokeStateHasChangedSafeAsync();
        }
    }

    /// <summary>Reloads pinned shortcuts without clearing the list when the call fails.</summary>
    private async Task RefreshShortcutsQuietAsync()
    {
        try
        {
            var result = await ShortcutApp.GetMyShortcutsAsync(ComponentCancellationToken);
            if (result == null)
            {
                return;
            }

            Shortcuts = result;
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            // Navigation/disposal is expected.
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            if (!IsDisposed)
            {
                ShortcutsLoaded = true;
            }
        }
    }

    /// <summary>
    /// Reloads the manage-dialog catalog. Never replaces a non-empty list with an empty
    /// result (transient menu/auth blips).
    /// </summary>
    private async Task RefreshAvailableShortcutsQuietAsync()
    {
        try
        {
            var refreshed = await ShortcutApp.GetAvailableAsync(ComponentCancellationToken);
            if (refreshed == null)
            {
                return;
            }

            if (refreshed.Count == 0 && AvailableShortcuts.Count > 0)
            {
                return;
            }

            AvailableShortcuts = refreshed;
        }
        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)
        {
            // Navigation/disposal is expected.
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    private static int GetModuleVisualWeight(ModuleStatsDto module)
    {
        var metricWeight = Math.Min(4, module.Metrics.Count) * 2;
        var breakdownWeight = module.Breakdowns.Sum(b => Math.Min(4, b.Slices.Count));
        var topWeight = Math.Min(4, module.TopItems.Count);
        return metricWeight + breakdownWeight + topWeight;
    }
}

/// <summary>Option used by the date-range select on the dashboard.</summary>
public sealed class DateRangeOption
{
    public DashboardDateRange Value { get; }
    public string Label { get; }

    public DateRangeOption(DashboardDateRange value, string label)
    {
        Value = value;
        Label = label;
    }
}
