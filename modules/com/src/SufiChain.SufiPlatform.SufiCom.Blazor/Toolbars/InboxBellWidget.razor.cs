using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

/// <summary>
/// Bell icon with unread badge and a popover of recent notifications, shown in the
/// SufiTheme toolbar. Connects to the inbox SignalR hub for live updates and falls
/// back to load-on-open when the hub is unavailable.
/// Visibility is gated by the Communication.Inbox feature and Inbox permission (via AuthorizeView).
/// </summary>
public partial class InboxBellWidget : IAsyncDisposable
{
    private const int RecentCount = 5;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    protected IInboxNotificationAppService InboxAppService { get; set; } = default!;

    [Inject]
    protected IInboxHubClientService HubClient { get; set; } = default!;

    protected IFeatureChecker FeatureChecker => LazyGetRequiredService(ref _featureChecker);
    private IFeatureChecker? _featureChecker;

    protected bool IsVisible { get; private set; }

    private bool _isOpen;
    private long _unreadCount;
    private bool _unreadCountLoaded;
    private List<InboxNotificationDto> _recent = new();
    private bool _recentLoaded;
    private bool _recentLoading;
    private bool _hubSubscribed;

    private bool ShowRecentSkeleton =>
        InboxFeedPresentation.ShowSkeleton(_recentLoaded, _recentLoading, _recent.Count);

    private bool ShowRecentEmpty =>
        InboxFeedPresentation.ShowEmpty(_recentLoaded, _recentLoading, _recent.Count);

    private static class LoadingKeys
    {
        public const string MarkAllAsRead = "inbox-mark-all-read";
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        IsVisible = await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Inbox);
        if (IsVisible)
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender || !IsVisible)
        {
            return;
        }

        try
        {
            var unread = await InboxAppService.GetUnreadCountAsync();
            _unreadCount = unread.UnreadCount;
            _unreadCountLoaded = true;
        }
        catch
        {
            // Unauthenticated or service unavailable; the AuthorizeView hides the widget anyway.
            _unreadCountLoaded = true;
            return;
        }

        if (await HubClient.TryConnectAsync())
        {
            HubClient.NotificationReceived += HandleNotificationReceivedAsync;
            HubClient.UnreadCountChanged += HandleUnreadCountChangedAsync;
            _hubSubscribed = true;
        }

        await InvokeAsync(StateHasChanged);
    }

    private Task HandleNotificationReceivedAsync(InboxNotificationDto notification, long unreadCount)
    {
        return InvokeAsync(() =>
        {
            _unreadCount = unreadCount;
            _unreadCountLoaded = true;

            if (_isOpen)
            {
                _recent.Insert(0, notification);
                if (_recent.Count > RecentCount)
                {
                    _recent = _recent.Take(RecentCount).ToList();
                }
            }

            StateHasChanged();
        });
    }

    private Task HandleUnreadCountChangedAsync(long unreadCount)
    {
        return InvokeAsync(() =>
        {
            _unreadCount = unreadCount;
            _unreadCountLoaded = true;
            StateHasChanged();
        });
    }

    protected virtual async Task ToggleAsync()
    {
        await HandleOpenChangedAsync(!_isOpen);
    }

    protected virtual async Task HandleOpenChangedAsync(bool open)
    {
        _isOpen = open;

        if (_isOpen)
        {
            await LoadRecentAsync();
        }
    }

    private async Task LoadRecentAsync()
    {
        _recentLoading = true;
        try
        {
            var result = await InboxAppService.GetListAsync(new GetInboxInput
            {
                MaxResultCount = RecentCount,
                Sorting = "CreationTime DESC"
            });

            _recent = result.Items.ToList();

            var unread = await InboxAppService.GetUnreadCountAsync();
            _unreadCount = unread.UnreadCount;
            _unreadCountLoaded = true;
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _recentLoading = false;
            _recentLoaded = true;
        }
    }

    protected virtual async Task MarkAllAsReadAsync()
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
            foreach (var item in _recent)
            {
                item.IsRead = true;
            }
        }, LoadingKeys.MarkAllAsRead);
    }

    protected virtual async Task OpenNotificationAsync(InboxNotificationDto notification)
    {
        if (!notification.IsRead)
        {
            try
            {
                await InboxAppService.MarkAsReadAsync(notification.Id);
                notification.IsRead = true;
                if (_unreadCount > 0)
                {
                    _unreadCount--;
                }
            }
            catch (Exception ex)
            {
                await HandleErrorAsync(ex);
            }
        }

        _isOpen = false;

        if (!string.IsNullOrWhiteSpace(notification.Url))
        {
            NavigationManager.NavigateTo(notification.Url);
        }
    }

    protected static string FormatBadge(long count)
    {
        return count > 99 ? "99+" : count.ToString();
    }

    protected static string GetSeverityIcon(InboxNotificationSeverity severity)
    {
        return severity switch
        {
            InboxNotificationSeverity.Success => "success",
            InboxNotificationSeverity.Warning => "warning",
            InboxNotificationSeverity.Error => "error",
            _ => "info"
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubSubscribed)
        {
            HubClient.NotificationReceived -= HandleNotificationReceivedAsync;
            HubClient.UnreadCountChanged -= HandleUnreadCountChangedAsync;
        }

        await Task.CompletedTask;
        GC.SuppressFinalize(this);
    }
}
