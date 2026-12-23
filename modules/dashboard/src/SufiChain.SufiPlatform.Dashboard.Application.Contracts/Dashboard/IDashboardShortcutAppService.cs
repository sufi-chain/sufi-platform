using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Manages the current user's personal shortcut widgets on the dashboard.
/// Each user can pin/unpin panel menu items and reorder them.
/// </summary>
public interface IDashboardShortcutAppService : IApplicationService
{
    /// <summary>Panel menu items the current user is authorized to pin.</summary>
    Task<List<AvailableShortcutDto>> GetAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>The current user's pinned shortcuts, in display order.</summary>
    Task<List<DashboardShortcutDto>> GetMyShortcutsAsync(CancellationToken cancellationToken = default);

    /// <summary>Pins a panel menu item by its menu key.</summary>
    Task<DashboardShortcutDto> AddShortcutAsync(
        AddShortcutInput input,
        CancellationToken cancellationToken = default);

    /// <summary>Unpins a shortcut by its menu key.</summary>
    Task RemoveShortcutAsync(
        RemoveShortcutInput input,
        CancellationToken cancellationToken = default);

    /// <summary>Reorders the current user's shortcuts.</summary>
    Task ReorderShortcutsAsync(
        ReorderShortcutsInput input,
        CancellationToken cancellationToken = default);
}

public class AvailableShortcutDto
{
    /// <summary>Matches <c>ApplicationMenuItem.Name</c>.</summary>
    public string MenuKey { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Icon { get; set; }

    /// <summary>True when the user has already pinned this item.</summary>
    public bool IsPinned { get; set; }
}

public class DashboardShortcutDto
{
    public string MenuKey { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Icon { get; set; }

    public int SortOrder { get; set; }
}

public class AddShortcutInput
{
    public string MenuKey { get; set; } = string.Empty;
}

public class RemoveShortcutInput
{
    public string MenuKey { get; set; } = string.Empty;
}

public class ReorderShortcutsInput
{
    /// <summary>Menu keys in the desired display order.</summary>
    public List<string> OrderedMenuKeys { get; set; } = new();
}
