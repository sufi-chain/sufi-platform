using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

public partial class NotificationPreferenceMatrix
{
    private static class LoadingKeys
    {
        public const string Load = "load-notification-matrix";
        public const string Save = "save-notification-matrix";
        public const string Reset = "reset-notification-matrix";
    }

    private static class ChannelFeatureNames
    {
        public const string MessagingEnable = "Communication.Enable";
        public const string EmailEnable = "Communication.Email.Enable";
        public const string Sms = "Communication.Sms";
        public const string Voice = "Communication.Voice";
    }

    [Parameter] public Guid? ProjectId { get; set; }

    [Parameter] public bool ShowInheritedColumn { get; set; }

    private INotificationPreferenceAppService NotificationPreferenceAppService =>
        LazyGetRequiredService(ref _notificationPreferenceAppService);

    private INotificationPreferenceAppService? _notificationPreferenceAppService;

    private IFeatureChecker FeatureChecker => LazyGetRequiredService(ref _featureChecker);

    private IFeatureChecker? _featureChecker;

    private List<NotificationPreferenceRowDto> _rows = new();
    private bool _loadFailed;
    private bool _emailEnabled = true;
    private bool _smsEnabled;
    private bool _voiceEnabled;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        LoadingStates[LoadingKeys.Load] = true;
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadFeatureGatesAsync();
        await LoadAsync();
    }

    public async Task LoadAsync()
    {
        _loadFailed = false;
        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                var matrix = await NotificationPreferenceAppService.GetMatrixAsync(new GetNotificationPreferencesInput
                {
                    ProjectId = ProjectId,
                    TenantGlobalOnly = !ProjectId.HasValue
                });

                _rows = matrix.Rows.ToList();
                _loadFailed = false;
            }
            catch (Exception exception)
            {
                _loadFailed = true;
                _rows = new();
                Logger.LogWarning(exception, "Notification preference matrix could not be loaded.");
            }
        }, LoadingKeys.Load);
    }

    private async Task LoadFeatureGatesAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(ChannelFeatureNames.MessagingEnable))
        {
            _emailEnabled = false;
            _smsEnabled = false;
            _voiceEnabled = false;
            return;
        }

        _emailEnabled = await FeatureChecker.IsEnabledAsync(ChannelFeatureNames.EmailEnable);
        _smsEnabled = await FeatureChecker.IsEnabledAsync(ChannelFeatureNames.Sms);
        _voiceEnabled = await FeatureChecker.IsEnabledAsync(ChannelFeatureNames.Voice);
    }

    private static bool HasChannel(NotificationPreferenceRowDto row, TicketingNotificationChannels channel)
    {
        return row.Channels.HasFlag(channel);
    }

    private void SetChannel(NotificationPreferenceRowDto row, TicketingNotificationChannels channel, bool enabled)
    {
        if (enabled)
        {
            row.Channels |= channel;
        }
        else
        {
            row.Channels &= ~channel;
        }

        if (ShowInheritedColumn && row.IsInherited)
        {
            row.HasOverride = true;
        }
    }

    private async Task SaveAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await NotificationPreferenceAppService.SaveMatrixAsync(new SaveNotificationPreferenceMatrixDto
            {
                ProjectId = ProjectId,
                Rows = _rows.Select(row => new NotificationPreferenceRowInputDto
                {
                    EventName = row.EventName,
                    Channels = row.Channels,
                    InheritFromGlobal = ShowInheritedColumn && row.IsInherited && !row.HasOverride
                        && row.Channels == row.EffectiveChannels
                }).ToList()
            });

            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task ResetAsync()
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await NotificationPreferenceAppService.ResetMatrixAsync(ProjectId);
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Reset);
    }
}
