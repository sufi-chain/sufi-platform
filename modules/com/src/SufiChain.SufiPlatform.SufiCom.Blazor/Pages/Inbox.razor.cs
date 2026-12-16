using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components.Common;
using SufiChain.SufiBlazor.Components;
using Microsoft.AspNetCore.Components.Web;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages;

/// <summary>
/// Card-based notification center for the current user: filter sidebar,
/// search, mark-as-read, mark-all, and delete actions.
/// </summary>
public partial class Inbox : SufiComComponentBase
{
    private List<InboxNotificationDto> _items = new();
    private List<InboxCategoryDto> _categories = new();
    private long _totalCount;
    private long _unreadCount;
    private int _pageIndex;
    private int _pageSize = 20;

    private bool _onlyUnread;
    private string? _categoryFilter;
    private InboxNotificationSeverity? _severityFilter;
    private string? _textFilter;
    private string? _appliedTextFilter;

    private bool _canDelete;
    private bool _initialLoadCompleted;
    private bool _loadFailed;

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IInboxNotificationAppService InboxAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private bool IsMobileWorkspacePage =>
        new Uri(NavigationManager.Uri).AbsolutePath.EndsWith("/mobile", StringComparison.OrdinalIgnoreCase);

    private static class LoadingKeys
    {
        public const string LoadNotifications = "inbox-load-notifications";
        public const string MarkAllAsRead = "inbox-mark-all-read";
    }

    private bool ShowFeedSkeleton =>
        InboxFeedPresentation.ShowSkeleton(
            _initialLoadCompleted,
            IsOperationLoading(LoadingKeys.LoadNotifications),
            _items.Count);

    private bool ShowFeedEmpty =>
        InboxFeedPresentation.ShowEmpty(
            _initialLoadCompleted,
            IsOperationLoading(LoadingKeys.LoadNotifications),
            _items.Count) && !_loadFailed;

    private bool ShowFeedError =>
        InboxFeedPresentation.ShowError(_initialLoadCompleted, _loadFailed, _items.Count);

    private bool HasActiveFilters =>
        _onlyUnread
        || !string.IsNullOrWhiteSpace(_categoryFilter)
        || _severityFilter.HasValue
        || !string.IsNullOrWhiteSpace(_appliedTextFilter)
        || !string.IsNullOrWhiteSpace(_textFilter);

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Inbox"];
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _canDelete = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Inbox.Default);
        await RefreshAsync();
    }

    private Task RefreshAsync()
    {
        return ExecuteWithLoadingAsync(LoadNotificationsAsync, LoadingKeys.LoadNotifications);
    }

    private async Task LoadNotificationsAsync()
    {
        try
        {
            _pageSize = InboxFeedPresentation.CapPageSize(_pageSize);
            var listTask = InboxAppService.GetListAsync(new GetInboxInput
            {
                SkipCount = Math.Max(0, _pageIndex * _pageSize),
                MaxResultCount = _pageSize,
                Sorting = "CreationTime DESC",
                OnlyUnread = _onlyUnread,
                Category = string.IsNullOrWhiteSpace(_categoryFilter) ? null : _categoryFilter,
                Severity = _severityFilter,
                Filter = string.IsNullOrWhiteSpace(_appliedTextFilter) ? null : _appliedTextFilter
            });
            var unreadTask = InboxAppService.GetUnreadCountAsync();
            var categoriesTask = _categories.Count == 0
                ? InboxAppService.GetCategoriesAsync()
                : Task.FromResult(_categories);

            await Task.WhenAll(listTask, unreadTask, categoriesTask);

            var result = await listTask;
            _items = InboxUnreadFilter.Apply(result.Items, _onlyUnread, item => item.IsRead).ToList();
            _totalCount = result.TotalCount;
            _unreadCount = (await unreadTask).UnreadCount;
            _categories = await categoriesTask;
            _loadFailed = false;
        }
        catch (Exception ex)
        {
            _loadFailed = true;
            await HandleErrorAsync(ex);
        }
        finally
        {
            _initialLoadCompleted = true;
        }
    }

    private async Task SetUnreadFilterAsync(bool onlyUnread)
    {
        if (_onlyUnread == onlyUnread)
        {
            return;
        }

        _onlyUnread = onlyUnread;
        _pageIndex = 0;
        await RefreshAsync();
    }

    private bool IsAllCategoriesSelected => string.IsNullOrWhiteSpace(_categoryFilter);

    private bool IsCategorySelected(string? categoryName) =>
        !string.IsNullOrWhiteSpace(categoryName)
        && string.Equals(_categoryFilter, categoryName, StringComparison.OrdinalIgnoreCase);

    private async Task OnCategoryChangedAsync(string? value)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value;
        if (string.Equals(_categoryFilter, normalized, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _categoryFilter = normalized;
        _pageIndex = 0;
        await RefreshAsync();
    }

    private async Task OnSeverityChangedAsync(InboxNotificationSeverity? value)
    {
        if (_severityFilter == value)
        {
            return;
        }

        _severityFilter = value;
        _pageIndex = 0;
        await RefreshAsync();
    }

    private async Task OnTextFilterChangedAsync()
    {
        if (string.IsNullOrWhiteSpace(_textFilter) && !string.IsNullOrWhiteSpace(_appliedTextFilter))
        {
            _appliedTextFilter = null;
            _pageIndex = 0;
            await RefreshAsync();
        }
    }

    private async Task HandleSearchKeyDown(KeyboardEventArgs e)
    {
        if (!string.Equals(e.Key, "Enter", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _appliedTextFilter = string.IsNullOrWhiteSpace(_textFilter) ? null : _textFilter.Trim();
        _pageIndex = 0;
        await RefreshAsync();
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshAsync();
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await RefreshAsync();
    }

    private async Task ClearFiltersAsync()
    {
        _onlyUnread = false;
        _categoryFilter = null;
        _severityFilter = null;
        _textFilter = null;
        _appliedTextFilter = null;
        _pageIndex = 0;
        await RefreshAsync();
    }

    private async Task OpenNotificationAsync(InboxNotificationDto notification)
    {
        try
        {
            if (!notification.IsRead)
            {
                await MarkAsReadQuietAsync(notification);
            }

            if (!string.IsNullOrWhiteSpace(notification.Url))
            {
                NavigationManager.NavigateTo(notification.Url);
            }
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    private async Task MarkAsReadAsync(InboxNotificationDto notification)
    {
        try
        {
            await MarkAsReadQuietAsync(notification);
            await Message.SuccessAsync(L["Message:NotificationMarkedAsRead"]);
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    private async Task MarkAsReadQuietAsync(InboxNotificationDto notification)
    {
        if (notification.IsRead)
        {
            return;
        }

        await InboxAppService.MarkAsReadAsync(notification.Id);
        notification.IsRead = true;
        notification.ReadTime = DateTime.UtcNow;
        if (_unreadCount > 0)
        {
            _unreadCount--;
        }
    }

    private async Task MarkAllAsReadAsync()
    {
        var confirmed = await Message.ConfirmAsync(L["MarkAllAsReadConfirm"]);
        if (!InboxUnreadFilter.ShouldMarkAll(confirmed))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await InboxAppService.MarkAllAsReadAsync();
            _unreadCount = 0;
            await Message.SuccessAsync(L["Message:AllNotificationsMarkedAsRead"]);
            await RefreshAsync();
        }, LoadingKeys.MarkAllAsRead);
    }

    private async Task DeleteAsync(InboxNotificationDto notification)
    {
        var confirmed = await Message.ConfirmAsync(L["DeleteNotification"]);
        if (!confirmed)
        {
            return;
        }

        try
        {
            await InboxAppService.DeleteAsync(notification.Id);
            await Message.SuccessAsync(L["Message:NotificationDeleted"]);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    private static SbColor GetSeverityColor(InboxNotificationSeverity severity)
    {
        return severity switch
        {
            InboxNotificationSeverity.Success => SbColor.Success,
            InboxNotificationSeverity.Warning => SbColor.Warning,
            InboxNotificationSeverity.Error => SbColor.Danger,
            _ => SbColor.Info
        };
    }

    private static string GetSeverityIcon(InboxNotificationSeverity severity)
    {
        return severity switch
        {
            InboxNotificationSeverity.Success => "success",
            InboxNotificationSeverity.Warning => "warning",
            InboxNotificationSeverity.Error => "error",
            _ => "info"
        };
    }

    private string? GetCategoryStyle(string? category)
    {
        var color = _categories
            .FirstOrDefault(c => string.Equals(c.Name, category, StringComparison.OrdinalIgnoreCase))?
            .Color;

        return string.IsNullOrWhiteSpace(color) ? null : $"background-color: {color};";
    }

    private static string GetCategorySwatchStyle(string? color)
    {
        return string.IsNullOrWhiteSpace(color)
            ? "background-color: var(--sb-color-border);"
            : $"background-color: {color};";
    }

    private string GetCategoryDisplayName(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return string.Empty;
        }

        return _categories
                   .FirstOrDefault(c => string.Equals(c.Name, category, StringComparison.OrdinalIgnoreCase))?
                   .DisplayName
               ?? category;
    }

    private static string TruncateBody(string body)
    {
        const int maxLength = 320;
        var trimmed = body.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength] + "…";
    }
}
