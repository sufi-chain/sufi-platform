using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.UI.Navigation;
using Volo.Abp;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Manages the current user's personal dashboard shortcut widgets. Shortcuts are
/// sourced from <see cref="StandardMenus.Main"/> (contributed by every module's
/// <c>IMenuContributor</c>), filtered to <c>/panel</c> routes the user is authorized
/// to see. Any authenticated user can pin/unpin and reorder menus they already have access to.
/// Persistence is a per-user JSON setting (<c>SufiDashboard.Shortcuts</c>).
/// </summary>
[Authorize]
public class DashboardShortcutAppService : SufiApplicationService, IDashboardShortcutAppService
{
    private readonly IMenuManager _menuManager;
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingsStore _settingsStore;

    /// <summary>
    /// Settings.Value is nvarchar(2048). Persist only MenuKey/SortOrder —
    /// Url/DisplayName/Icon are resolved from the live menu on read.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private const int MaxStoredShortcuts = 40;

    public DashboardShortcutAppService(
        IMenuManager menuManager,
        ISettingProvider settingProvider,
        ISettingsStore settingsStore)
    {
        _menuManager = menuManager;
        _settingProvider = settingProvider;
        _settingsStore = settingsStore;
    }

    public virtual async Task<List<AvailableShortcutDto>> GetAvailableAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var items = await GetAuthorizedPanelItemsAsync(cancellationToken);
            var pinned = (await GetStoredAsync(cancellationToken))
                .GroupBy(s => s.MenuKey, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            return items
                .OrderBy(i => i.DisplayName)
                .Select(i => new AvailableShortcutDto
                {
                    MenuKey = i.Name,
                    Url = i.Url ?? string.Empty,
                    DisplayName = i.DisplayName ?? i.Name,
                    Icon = i.Icon,
                    IsPinned = pinned.ContainsKey(i.Name)
                })
                .ToList();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return [];
        }
    }

    public virtual async Task<List<DashboardShortcutDto>> GetMyShortcutsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var stored = await GetStoredAsync(cancellationToken);
            var items = await GetAuthorizedPanelItemsAsync(cancellationToken);
            var byKey = new Dictionary<string, ApplicationMenuItem>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                // Two contributors can register the same menu name. ToDictionary throws
                // ArgumentException, which fails the production dashboard load.
                byKey.TryAdd(item.Name, item);
            }

            return stored
                .Where(s => byKey.ContainsKey(s.MenuKey))
                .OrderBy(s => s.SortOrder)
                .Select(s =>
                {
                    var item = byKey[s.MenuKey];
                    return new DashboardShortcutDto
                    {
                        MenuKey = s.MenuKey,
                        Url = item.Url ?? string.Empty,
                        DisplayName = item.DisplayName ?? item.Name,
                        Icon = item.Icon,
                        SortOrder = s.SortOrder
                    };
                })
                .ToList();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Fail soft: the dashboard must leave the shortcuts skeleton instead of hanging
            // the shell or sidebar flyouts on a menu/permission stall.
            return [];
        }
    }

    public virtual async Task<DashboardShortcutDto> AddShortcutAsync(
        AddShortcutInput input,
        CancellationToken cancellationToken = default)
    {
        var items = await GetAuthorizedPanelItemsAsync(cancellationToken);
        var item = items.FirstOrDefault(i => i.Name == input.MenuKey)
            ?? throw new BusinessException("SufiDashboard:ShortcutNotAvailable");

        var stored = await GetStoredAsync(cancellationToken);
        if (stored.All(s => s.MenuKey != input.MenuKey))
        {
            if (stored.Count >= MaxStoredShortcuts)
            {
                throw new BusinessException("SufiDashboard:ShortcutLimitReached");
            }

            stored.Add(new StoredShortcut
            {
                MenuKey = item.Name,
                SortOrder = stored.Count == 0 ? 0 : stored.Max(s => s.SortOrder) + 1
            });
            await SaveStoredAsync(stored, cancellationToken);
        }

        return new DashboardShortcutDto
        {
            MenuKey = item.Name,
            Url = item.Url ?? string.Empty,
            DisplayName = item.DisplayName ?? item.Name,
            Icon = item.Icon,
            SortOrder = stored.First(s => s.MenuKey == item.Name).SortOrder
        };
    }

    public virtual async Task RemoveShortcutAsync(
        RemoveShortcutInput input,
        CancellationToken cancellationToken = default)
    {
        var stored = await GetStoredAsync(cancellationToken);
        var removed = stored.RemoveAll(s => s.MenuKey == input.MenuKey);
        if (removed > 0)
        {
            await SaveStoredAsync(stored, cancellationToken);
        }
    }

    public virtual async Task ReorderShortcutsAsync(
        ReorderShortcutsInput input,
        CancellationToken cancellationToken = default)
    {
        var stored = await GetStoredAsync(cancellationToken);
        var byKey = stored
            .GroupBy(s => s.MenuKey, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        for (var i = 0; i < input.OrderedMenuKeys.Count; i++)
        {
            var key = input.OrderedMenuKeys[i];
            if (byKey.TryGetValue(key, out var s))
            {
                s.SortOrder = i;
            }
        }

        await SaveStoredAsync(stored, cancellationToken);
    }

    private async Task<List<ApplicationMenuItem>> GetAuthorizedPanelItemsAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // IMenuManager.GetAsync already drops items the current user cannot see, so a second
        // per-item IsGrantedAsync pass is redundant and stalls the dashboard under load.
        var menu = await _menuManager.GetAsync(StandardMenus.Main);
        cancellationToken.ThrowIfCancellationRequested();

        var flat = new List<ApplicationMenuItem>();
        Flatten(menu.Items, flat, cancellationToken);
        return flat
            .Where(item =>
                !string.IsNullOrEmpty(item.Url)
                && item.Url.StartsWith("/panel", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static void Flatten(
        IList<ApplicationMenuItem> items,
        List<ApplicationMenuItem> result,
        CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!string.IsNullOrEmpty(item.Url))
            {
                result.Add(item);
            }

            if (item.Items.Count > 0)
            {
                Flatten(item.Items, result, cancellationToken);
            }
        }
    }

    private async Task<List<StoredShortcut>> GetStoredAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var json = await _settingProvider.GetOrNullAsync(DashboardSettings.Shortcuts);
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<StoredShortcut>();
        }

        try
        {
            var stored = JsonSerializer.Deserialize<List<StoredShortcut>>(json, JsonOptions) ?? new List<StoredShortcut>();
            return Deduplicate(stored);
        }
        catch
        {
            return new List<StoredShortcut>();
        }
    }

    private async Task SaveStoredAsync(
        List<StoredShortcut> stored,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userId = CurrentUser.Id ?? throw new BusinessException("SufiDashboard:NotAuthenticated");

        // Drop denormalized / legacy fields (Url, Hotkey, etc.) — persist MenuKey + SortOrder only.
        var compact = Deduplicate(stored)
            .Select(s => new StoredShortcut
            {
                MenuKey = s.MenuKey,
                SortOrder = s.SortOrder
            })
            .ToList();

        var json = JsonSerializer.Serialize(compact, JsonOptions);
        if (json.Length > SettingConsts.MaxValueLengthValue)
        {
            throw new BusinessException("SufiDashboard:ShortcutStorageFull");
        }

        await _settingsStore.SetAsync(
            DashboardSettings.Shortcuts,
            json,
            UserSettingValueProvider.ProviderName,
            userId.ToString());
        cancellationToken.ThrowIfCancellationRequested();
    }

    private static List<StoredShortcut> Deduplicate(List<StoredShortcut> stored)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var unique = new List<StoredShortcut>();
        foreach (var item in stored.OrderBy(s => s.SortOrder))
        {
            if (string.IsNullOrWhiteSpace(item.MenuKey) || !seen.Add(item.MenuKey))
            {
                continue;
            }

            unique.Add(item);
        }

        return unique;
    }

    private sealed class StoredShortcut
    {
        public string MenuKey { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
