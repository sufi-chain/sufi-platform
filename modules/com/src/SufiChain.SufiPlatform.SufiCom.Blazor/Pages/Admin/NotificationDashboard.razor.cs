using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components.Feedback;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Notifications.View)]
public partial class NotificationDashboard : SufiComComponentBase
{
    protected static class LoadingKeys
    {
        public const string LoadDashboard = "load-dashboard";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected INotificationComposerAppService NotificationAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private NotificationDashboardDto _dashboard = new();
    private bool _dashboardResolved;
    private bool _dashboardLoaded;
    private bool _dashboardFailed;
    private IReadOnlyList<NotificationChannelStatDto> _channelStats = Array.Empty<NotificationChannelStatDto>();
    private DateOnly? _startDate;
    private DateOnly? _endDate;

    protected override void OnInitialized()
    {
        LoadingStates[LoadingKeys.LoadDashboard] = true;
        PageLayout.Title = L["NotificationDashboard"];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await LoadDashboardAsync();
        }
    }

    private Task LoadDashboardAsync()
    {
        _dashboardFailed = false;
        if (!_dashboardLoaded)
        {
            _dashboardResolved = false;
        }

        return ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                var input = new NotificationDashboardInput
                {
                    StartDate = _startDate?.ToDateTime(TimeOnly.MinValue),
                    EndDate = _endDate?.ToDateTime(TimeOnly.MinValue)
                };

                _dashboard = await NotificationAppService.GetDashboardAsync(input);
                _channelStats = (_dashboard.Channels ?? new List<NotificationChannelStatDto>()).AsReadOnly();
                _dashboardLoaded = true;
                _dashboardFailed = false;
            }
            catch (Exception exception)
            {
                _dashboardFailed = true;
                Logger.LogWarning(exception, "Notification dashboard could not be loaded.");
            }
            finally
            {
                _dashboardResolved = true;
            }
        }, LoadingKeys.LoadDashboard);
    }

    private async Task ApplyRangeAsync()
    {
        await LoadDashboardAsync();
    }

    private async Task ClearRangeAsync()
    {
        _startDate = null;
        _endDate = null;
        await LoadDashboardAsync();
    }

    private void NavigateToComposeAsync()
    {
        NavigationManager.NavigateTo("/panel/communications/providers/notifications/compose");
    }

    private static SbStatusType SeverityPillStatus(InboxNotificationSeverity severity) => severity switch
    {
        InboxNotificationSeverity.Success => SbStatusType.Success,
        InboxNotificationSeverity.Warning => SbStatusType.Warning,
        InboxNotificationSeverity.Error => SbStatusType.Error,
        _ => SbStatusType.Info
    };
}
