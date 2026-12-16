using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Http.Client;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin;

public partial class Gateways : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys { public const string Load="load"; public const string Save="save"; }
    private IAdminGatewayConfigAppService AppService => LazyGetRequiredService(ref _service);
    private IAdminGatewayConfigAppService? _service;
    protected SbDataGrid<GatewayConfigDto>? _grid; protected long _totalCount; protected int _pageIndex; protected int _pageSize=20; protected bool _open; protected Guid? _editId;
    protected SaveGatewayConfigDto _edit=new(); protected List<ProviderDescriptorDto> _providers=[]; protected ProviderDescriptorDto? _descriptor; protected List<GatewayParameterRow> _parameterRows=[]; protected string _currencies=""; protected List<string> _currencyTags=[];
    protected PaymentCallbackOriginDto? _callbackOrigin; protected string? _editCallbackUrl;
    protected HashSet<string> _clearedParameters = new(StringComparer.OrdinalIgnoreCase);
    protected string? _parameterErrorName;
    protected string? _parameterError;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:SufiFinance.Payments.Gateways"];
        _providers = await AppService.GetProvidersAsync();
        _callbackOrigin = await AppService.GetCallbackOriginAsync(_providers.FirstOrDefault()?.Key);
    }
    protected async Task<SbDataResponse<GatewayConfigDto>> LoadAsync(SbDataRequest request){var result=await AppService.GetListAsync(new(){SkipCount=request.PageIndex*request.PageSize,MaxResultCount=request.PageSize,Sorting="SortOrder, Name"});_totalCount=result.TotalCount;return new(result.Items,result.TotalCount);}
    protected Task RefreshAsync()=>ExecuteWithLoadingAsync(()=>_grid?.RefreshDataAsync()??Task.CompletedTask,LoadingKeys.Load);
    protected Task OnPageChangedAsync(int value){_pageIndex=value;return RefreshAsync();} protected Task OnPageSizeChangedAsync(int value){_pageSize=value;_pageIndex=0;return RefreshAsync();}
    protected async Task OpenCreateAsync(){_editId=null;_clearedParameters.Clear();_edit=new(){IsActive=true,TimeoutMinutes=SufiFinancePaymentsConsts.DefaultTimeoutMinutes,ProviderKey=_providers.FirstOrDefault()?.Key??""};_currencies="";_currencyTags=[];SelectDescriptor();await RefreshEditCallbackUrlAsync();_open=true;}
    protected async Task OpenEditAsync(Guid id){var item=await AppService.GetAsync(id);_editId=id;_clearedParameters.Clear();_edit=new(){Name=item.Name,ProviderKey=item.ProviderKey,IsActive=item.IsActive,SortOrder=item.SortOrder,TimeoutMinutes=item.TimeoutMinutes,Environment=item.Environment,SupportedCurrencyCodes=[..item.SupportedCurrencyCodes],Parameters=new(item.Parameters)};_currencies=string.Join(", ",item.SupportedCurrencyCodes);_currencyTags=SplitCurrencies(_currencies);SelectDescriptor();await RefreshEditCallbackUrlAsync();_open=true;}
    protected Task OnCurrenciesChangedAsync(List<string> tags){_currencyTags=tags;_currencies=string.Join(", ",tags);return Task.CompletedTask;}
    protected async Task ProviderChangedAsync(string? value){_edit.ProviderKey=value??"";SelectDescriptor();await RefreshEditCallbackUrlAsync();}
    protected Task EnvironmentChangedAsync(string? value){if(Enum.TryParse<GatewayEnvironment>(value,out var result))_edit.Environment=result;return Task.CompletedTask;}
    private async Task RefreshEditCallbackUrlAsync()
    {
        var origin = await AppService.GetCallbackOriginAsync(_edit.ProviderKey);
        _callbackOrigin = origin;
        _editCallbackUrl = origin.SampleCallbackUrl;
    }
    protected async Task SaveAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _parameterErrorName = null;
            _parameterError = null;
            _edit.SupportedCurrencyCodes = _currencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).Distinct().ToList();
            _edit.Parameters = _parameterRows.ToDictionary(row => row.Name, row => row.Value);
            _edit.ClearedParameterNames = _clearedParameters.ToList();
            var missing = _parameterRows.FirstOrDefault(row =>
                row.IsRequired && string.IsNullOrWhiteSpace(row.Value) && !ShowsSavedSecret(row));
            if (missing != null)
            {
                SetParameterError(missing.Name, missing.DisplayName);
                return;
            }

            try
            {
                if (_editId.HasValue)
                {
                    await AppService.UpdateAsync(_editId.Value, _edit);
                }
                else
                {
                    await AppService.CreateAsync(_edit);
                }
            }
            catch (AbpRemoteCallException ex)
                when (ex.Error?.Code == SufiFinancePaymentsErrorCodes.GatewayParameterRequired)
            {
                var display = ex.Error.Data?["ParameterName"]?.ToString() ?? string.Empty;
                var name = _parameterRows.FirstOrDefault(row =>
                    string.Equals(row.DisplayName, display, StringComparison.OrdinalIgnoreCase))?.Name
                    ?? _parameterRows.FirstOrDefault(row =>
                        string.Equals(row.Name, display, StringComparison.OrdinalIgnoreCase))?.Name;
                SetParameterError(name ?? display, string.IsNullOrWhiteSpace(display) ? name ?? display : display);
                return;
            }

            _open = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await RefreshAsync();
        }, LoadingKeys.Save);
    }

    private void SetParameterError(string name, string displayName)
    {
        _parameterErrorName = name;
        _parameterError = L["SufiFinance.Payments:GatewayParameterRequired"].Value
            .Replace("{ParameterName}", displayName);
    }
    protected async Task ClearSecretAsync(GatewayParameterRow parameter)
    {
        if (!await Message.ConfirmAsync(L["Payments:ConfirmRemoveSecret", parameter.DisplayName]))
        {
            return;
        }

        _clearedParameters.Add(parameter.Name);
        parameter.Value = string.Empty;
    }
    protected static bool ShowsSavedSecret(GatewayParameterRow parameter) =>
        parameter.IsSecret && parameter.Value == SufiFinancePaymentsConsts.MaskedGatewaySecret;
    protected async Task TestAsync(Guid id){var result=await AppService.TestAsync(id);await Message.InfoAsync(result.IsHealthy==true?L["Payments:GatewayHealthy"]:L["Payments:GatewayUnhealthy"]);await RefreshAsync();}
    protected string ProviderLabel(GatewayConfigDto item) =>
        _providers.FirstOrDefault(provider => provider.Key == item.ProviderKey)?.DisplayName ?? item.ProviderKey;
    protected async Task ToggleAsync(GatewayConfigDto item)
    {
        var activate = !item.IsActive;
        if (!activate && !await Message.ConfirmAsync(L["Payments:ConfirmDeactivateGateway"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await AppService.SetActiveAsync(item.Id, activate);
            await Message.SuccessAsync(L[activate ? "Payments:GatewayActivated" : "Payments:GatewayDeactivated"]);
            await RefreshAsync();
        }, item.Id.ToString());
    }
    protected Task CloseAsync(){_open=false;return Task.CompletedTask;} protected Task OnOpenChangedAsync(bool value){_open=value;return Task.CompletedTask;}
    private static List<string> SplitCurrencies(string value)=>value.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).ToList();
    private void SelectDescriptor()
    {
        _descriptor=_providers.FirstOrDefault(x=>x.Key==_edit.ProviderKey);
        _parameterRows=_descriptor?.Parameters.Select(parameter=>new GatewayParameterRow
        {
            Name=parameter.Name,
            DisplayName=parameter.DisplayName,
            IsRequired=parameter.IsRequired,
            IsSecret=parameter.IsSecret,
            Value=_edit.Parameters.GetValueOrDefault(parameter.Name)
        }).ToList()??[];
    }

    protected sealed class GatewayParameterRow
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public bool IsSecret { get; set; }
        public string? Value { get; set; }
    }
}
