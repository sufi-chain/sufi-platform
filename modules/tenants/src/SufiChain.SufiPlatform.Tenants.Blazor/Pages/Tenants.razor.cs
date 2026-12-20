using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Features.Blazor.Components;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.Tenants;
using SufiChain.SufiPlatform.Tenants.Hooshvare;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.Tenants.Blazor.Pages;

public partial class Tenants : TenantsComponentBase
{
    /// <summary>
    /// Provider name for tenant features ("T" = TenantFeatureValueProvider.ProviderName)
    /// </summary>
    private const string TenantFeatureProviderName = "T";

    private static class LoadingKeys
    {
        public const string LoadTenants = "load-tenants";
        public const string DeleteTenant = "delete-tenant";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITenantAppService TenantAppService => LazyGetRequiredService(ref _tenantAppService);
    private ITenantAppService? _tenantAppService;

    private SbDataGrid<TenantDto>? _gridRef;
    private string? _filter;
    private int _pageIndex = 0;
    private int _pageSize = 10;
    private long _totalCount;

    private bool _showInitialSkeleton = true;

    private bool? _canCreateTenant;

    private bool _showCreateModal;
    private bool _showEditModal;
    private TenantDto? _selectedTenant;

    private FeaturesModal _featureManagementModal = default!;

    protected override void OnInitialized()
    {
        SetupPageLayout();
        _showInitialSkeleton = CurrentTenant.Id == null;
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _canCreateTenant = CurrentTenant.Id == null &&
            await IsGrantedAsync(TenantsPermissions.Tenants.Create);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        
        if (firstRender && CurrentTenant.Id == null)
        {
            await RefreshGridAsync();
            _showInitialSkeleton = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void SetupPageLayout()
    {
        PageLayout.Title = L["Tenants"];
        // Breadcrumbs are auto-generated from menu hierarchy by the layout
    }

    private async Task<SbDataResponse<TenantDto>> LoadTenantsDataAsync(SbDataRequest request)
    {
        var result = await TenantAppService.GetListAsync(new GetTenantsInput
        {
            Filter = request.GetFilterValue("Name") ?? _filter,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize
        });

        _totalCount = result.TotalCount;
        return new SbDataResponse<TenantDto>(result.Items, result.TotalCount);
    }

    private Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadTenants);
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    private void ShowCreateModal()
    {
        _showCreateModal = true;
    }

    private void ShowEditModal(TenantDto tenant)
    {
        _selectedTenant = tenant;
        _showEditModal = true;
    }

    private void OpenTenantSettings(TenantDto tenant)
    {
        NavigationManager.NavigateTo($"/panel/admin/tenant-management/tenants/{tenant.Id}/settings");
    }

    private async Task OnTenantCreatedAsync()
    {
        _showCreateModal = false;
        await Notify.SuccessAsync(L["TenantCreatedSuccessfully"]);
        await RefreshGridAsync();
    }

    private async Task OnTenantUpdatedAsync()
    {
        _showEditModal = false;
        await Notify.SuccessAsync(L["TenantUpdatedSuccessfully"]);
        await RefreshGridAsync();
    }

    private async Task DeleteTenantAsync(TenantDto tenant)
    {
        if (!await Message.ConfirmAsync(L["DeleteTenantConfirmation", tenant.Name!]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await TenantAppService.DeleteAsync(tenant.Id);
            await Notify.SuccessAsync(L["TenantDeletedSuccessfully"]);
            await RefreshGridAsync();
        }, LoadingKeys.DeleteTenant);
    }

    /// <summary>
    /// Opens the feature management modal for host-level features.
    /// </summary>
    private async Task ShowHostFeaturesModal()
    {
        await _featureManagementModal.OpenAsync(
            TenantFeatureProviderName,
            null, // null key = host features
            L["HostFeatures"]
        );
    }

    /// <summary>
    /// Opens the feature management modal for a specific tenant's features.
    /// </summary>
    private async Task ShowTenantFeaturesModal(TenantDto tenant)
    {
        await _featureManagementModal.OpenAsync(
            TenantFeatureProviderName,
            tenant.Id.ToString(),
            tenant.Name
        );
    }

    private IReadOnlyDictionary<string, string> BuildHooshvareContext()
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_selectedTenant != null)
        {
            context[TenantsDiagnosticsHooshvareKeys.Context.TenantId] = _selectedTenant.Id.ToString();
        }

        return context;
    }
}
