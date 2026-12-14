using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

[Authorize(ChatPermissions.Usage.View)]
public partial class ChatUsagePage : ChatComponentBase
{
    [Inject]
    protected IFeatureChecker FeatureChecker { get; set; } = default!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    protected IChatSettingsAppService? SettingsAppService =>
        IsDisposed ? _settingsAppService : LazyGetService(ref _settingsAppService);
    private IChatSettingsAppService? _settingsAppService;

    protected IChatAiUsageAppService? AiUsageAppService =>
        IsDisposed ? _aiUsageAppService : LazyGetService(ref _aiUsageAppService);
    private IChatAiUsageAppService? _aiUsageAppService;

    protected IChatAssistantAvailabilityAppService? AssistantAvailabilityAppService =>
        IsDisposed ? _assistantAvailabilityAppService : LazyGetService(ref _assistantAvailabilityAppService);
    private IChatAssistantAvailabilityAppService? _assistantAvailabilityAppService;

    private SbDataGrid<ChatAiUsageReservationDto>? _reservationsGridRef;

    protected bool ChatEnabled { get; set; }

    protected bool UsageGuardEnabled { get; set; }

    protected bool AiUsageGuardEnabled { get; set; }

    protected bool CanViewAiUsage { get; set; }

    protected bool CanManageSettings { get; set; }

    protected ChatSettingsDto? Settings { get; set; }

    protected ChatAiUsageDashboardDto? Dashboard { get; set; }

    protected ChatAssistantAvailabilityDto? AssistantAvailability { get; set; }

    protected ChatAiUsagePolicyDto? Policy { get; set; }

    protected int ReservationTotalCount { get; set; }

    protected int ReservationPageIndex { get; set; }

    protected int ReservationPageSize { get; set; } = 10;

    protected sealed record TierSummary(string LabelKey, SbColor Color, ChatUsageTierSettingsDto Dto);

    protected IReadOnlyList<TierSummary> TierSummaries => Settings == null
        ? Array.Empty<TierSummary>()
        : new[]
        {
            new TierSummary("Tier:PublicAnonymous", SbColor.Warning, Settings.PublicAnonymous),
            new TierSummary("Tier:PublicAuthenticated", SbColor.Info, Settings.PublicAuthenticated),
            new TierSummary("Tier:Internal", SbColor.Primary, Settings.Internal)
        };

    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string LoadAiDashboard = "load-ai-dashboard";
        public const string LoadReservations = "load-reservations";
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender && CanViewAiUsage && !IsDisposed)
        {
            await RefreshReservationsGridAsync();
        }
    }

    protected virtual Task LoadAsync()
    {
        if (IsDisposed)
        {
            return Task.CompletedTask;
        }

        return ExecuteWithLoadingAsync(async () =>
        {
            ChatEnabled = await FeatureChecker.IsEnabledAsync(ChatFeatures.Enable);
            if (IsDisposed)
            {
                return;
            }

            UsageGuardEnabled = ChatEnabled;
            AiUsageGuardEnabled = await FeatureChecker.IsEnabledAsync(ChatFeatures.Ai.UsageGuard);
            if (IsDisposed)
            {
                return;
            }

            CanViewAiUsage = await IsGrantedAsync(ChatPermissions.AiUsage.View);
            if (IsDisposed)
            {
                return;
            }

            CanManageSettings = await IsGrantedAsync(ChatPermissions.Settings.Manage);
            if (IsDisposed)
            {
                return;
            }

            if (SettingsAppService != null && CanManageSettings)
            {
                try
                {
                    Settings = await SettingsAppService.GetAsync();
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch
                {
                    Settings = null;
                }
            }

            if (CanViewAiUsage)
            {
                await LoadAiDashboardAsync();
            }
        }, LoadingKeys.Load);
    }

    protected virtual async Task LoadAiDashboardAsync()
    {
        if (IsDisposed || AiUsageAppService == null || AssistantAvailabilityAppService == null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            AssistantAvailability = await AssistantAvailabilityAppService.GetAsync();
            if (IsDisposed)
            {
                return;
            }

            Dashboard = await AiUsageAppService.GetDashboardAsync(new GetChatAiUsageDashboardInput());
            if (IsDisposed)
            {
                return;
            }

            Policy = await AiUsageAppService.GetEffectivePolicyAsync();
        }, LoadingKeys.LoadAiDashboard);
    }

    protected virtual async Task<SbDataResponse<ChatAiUsageReservationDto>> LoadReservationsDataAsync(SbDataRequest request)
    {
        if (IsDisposed || AiUsageAppService == null)
        {
            return new SbDataResponse<ChatAiUsageReservationDto>(Array.Empty<ChatAiUsageReservationDto>(), 0);
        }

        try
        {
            var result = await AiUsageAppService.GetReservationsAsync(new GetChatAiUsageReservationsInput
            {
                MaxResultCount = request.PageSize,
                SkipCount = Math.Max(0, request.PageIndex * request.PageSize)
            });

            if (IsDisposed)
            {
                return new SbDataResponse<ChatAiUsageReservationDto>(Array.Empty<ChatAiUsageReservationDto>(), 0);
            }

            ReservationTotalCount = (int)result.TotalCount;
            return new SbDataResponse<ChatAiUsageReservationDto>(result.Items, result.TotalCount);
        }
        catch (ObjectDisposedException)
        {
            return new SbDataResponse<ChatAiUsageReservationDto>(Array.Empty<ChatAiUsageReservationDto>(), 0);
        }
    }

    protected virtual Task RefreshReservationsGridAsync()
    {
        if (IsDisposed)
        {
            return Task.CompletedTask;
        }

        return ExecuteWithLoadingAsync(
            () => _reservationsGridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadReservations);
    }

    protected virtual async Task OnReservationPageChangedAsync(int pageIndex)
    {
        ReservationPageIndex = pageIndex;
        await RefreshReservationsGridAsync();
    }

    protected virtual async Task RefreshAsync()
    {
        await LoadAsync();
        if (!IsDisposed && CanViewAiUsage)
        {
            await RefreshReservationsGridAsync();
        }
    }

    protected virtual void OpenSettings()
    {
        NavigationManager.NavigateTo("/panel/admin/communications/chat/settings");
    }
}
