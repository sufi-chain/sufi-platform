using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Blazor;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
namespace SufiChain.SufiPlatform.SufiFinance.Pages.Currencies;
public partial class CurrencyList : SufiFinanceComponentBase
{
 protected static class LoadingKeys { public const string Load="load"; public const string Save="save"; }
 [Inject] protected IPageLayout PageLayout { get; set; } = default!;
 private ISufiFinanceCurrencyAppService Service => LazyGetRequiredService(ref _service); private ISufiFinanceCurrencyAppService? _service;
 private SbDataGrid<CurrencyDto>? _grid; private long _totalCount; private int _pageIndex; private int _pageSize=20; private string? _filter; private string? _errorMessage; private bool _dialogOpen; private Guid? _editingId; private CreateUpdateCurrencyDto _model=new(); private string _precisionText="0"; private string _ratioText="1";
 protected override Task OnInitializedAsync() { PageLayout.Title=L["Currencies"]; return Task.CompletedTask; }
 protected override async Task OnAfterRenderAsync(bool firstRender) { await base.OnAfterRenderAsync(firstRender); if(firstRender) await RefreshAsync(); }
 protected async Task<SbDataResponse<CurrencyDto>> LoadDataAsync(SbDataRequest request)
 {
  try { _errorMessage=null; var sorting=request.Sorts.Count>0?string.Join(", ",request.Sorts.Select(s=>s.Direction==SbSortDirection.Descending?$"{s.Field} DESC":s.Field)):"Code"; var result=await Service.GetListAsync(new GetCurrencyListInput{Filter=request.GetFilterValue("Code","Name","Symbol")??_filter,Sorting=sorting,SkipCount=Math.Max(0,request.PageIndex*request.PageSize),MaxResultCount=request.PageSize}); _totalCount=result.TotalCount; return new(result.Items,result.TotalCount); }
  catch(Exception ex) { Logger.LogWarning(ex, "Currency list could not be loaded."); _errorMessage=L["CurrenciesLoadFailed"]; _totalCount=0; return new([],0); }
 }
 protected Task RefreshAsync()=>ExecuteWithLoadingAsync(()=>_grid?.RefreshDataAsync()??Task.CompletedTask,LoadingKeys.Load);
 protected async Task ApplyFilterAsync(){_pageIndex=0;await RefreshAsync();}
 protected Task OpenCreateAsync(){_editingId=null;_model=new CreateUpdateCurrencyDto{BaseUnitRatio=1m};_precisionText="0";_ratioText="1";_dialogOpen=true;return Task.CompletedTask;}
 protected Task OpenEditAsync(CurrencyDto item){_editingId=item.Id;_model=new(){Code=item.Code,Name=item.Name,Symbol=item.Symbol,Precision=item.Precision,RoundingMode=item.RoundingMode,BaseUnitCode=item.BaseUnitCode,BaseUnitRatio=item.BaseUnitRatio};_precisionText=item.Precision.ToString();_ratioText=item.BaseUnitRatio.ToString(System.Globalization.CultureInfo.InvariantCulture);_dialogOpen=true;return Task.CompletedTask;}
 protected async Task SaveAsync(){await ExecuteWithLoadingAsync(async()=>{if(!int.TryParse(_precisionText,out var precision)||!decimal.TryParse(_ratioText,System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out var ratio)){await Message.ErrorAsync(L["InvalidCurrencyMetadata"]);return;}_model.Precision=precision;_model.BaseUnitRatio=ratio;if(_editingId.HasValue)await Service.UpdateAsync(_editingId.Value,_model);else await Service.CreateAsync(_model);_dialogOpen=false;await Message.SuccessAsync(L["SavedSuccessfully"]);await RefreshAsync();},LoadingKeys.Save);}
 protected async Task ToggleActiveAsync(CurrencyDto item){if(!await Message.ConfirmAsync(item.IsActive?L["ConfirmDeactivateCurrency"]:L["ConfirmActivateCurrency"]))return;await Service.SetActiveAsync(item.Id,!item.IsActive);await RefreshAsync();}
 protected async Task DeleteAsync(CurrencyDto item)
 {
  if (!await Message.ConfirmAsync(L["ConfirmDeleteCurrency"]))
  {
   return;
  }

  await ExecuteWithLoadingAsync(async () =>
  {
   await Service.DeleteAsync(item.Id);
   await Message.SuccessAsync(L["DeletedSuccessfully"]);
   await RefreshAsync();
  }, LoadingKeys.Save);
 }
 protected Task OnRoundingModeChangedAsync(CurrencyRoundingMode value){_model.RoundingMode=value;return Task.CompletedTask;}
 protected Task CloseDialogAsync(){_dialogOpen=false;return Task.CompletedTask;} protected Task OnDialogOpenChangedAsync(bool value){_dialogOpen=value;return Task.CompletedTask;}
 protected async Task OnPageIndexChangedAsync(int value){_pageIndex=value;await RefreshAsync();} protected async Task OnPageSizeChangedAsync(int value){_pageSize=value;_pageIndex=0;await RefreshAsync();}
}
