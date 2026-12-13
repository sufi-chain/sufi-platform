using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin;

public partial class Invoices : SufiFinanceInvoicingComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; public const string Issue = "issue"; public const string Cancel = "cancel"; public const string Delete = "delete"; }
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    private IAdminInvoiceAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminInvoiceAppService? _appService;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;
    protected bool _printEnabled;
    protected SbDataGrid<InvoiceDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _filter;
    protected Guid? _filterCustomerId;
    protected string? _currencyCode;
    protected string _status = string.Empty;
    protected bool _detailsOpen;
    protected bool _cancelOpen;
    protected Guid? _cancellingId;
    protected string _cancelReason = string.Empty;
    protected InvoiceDto? _selected;

    protected async Task<SbDataResponse<InvoiceDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetInvoicesInput { Filter = request.GetFilterValue("Number", "CurrencyCode") ?? _filter, CustomerUserId = _filterCustomerId, CurrencyCode = string.IsNullOrWhiteSpace(_currencyCode) ? null : _currencyCode.Trim().ToUpperInvariant(), Status = Enum.TryParse<InvoiceStatus>(_status, out var status) ? status : null, Sorting = "CreationTime DESC", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }
    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnStatusChangedAsync(string? value) { _status = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected Task OnFilterCustomerChangedAsync(Guid? value) { _filterCustomerId = value; return Task.CompletedTask; }
    protected Task OnFilterCurrencyChangedAsync(string? value) { _currencyCode = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected Task OpenCreateAsync()
    {
        Navigation.NavigateTo("/panel/finance/invoices/new");
        return Task.CompletedTask;
    }
    protected Task OpenEditAsync(Guid id)
    {
        Navigation.NavigateTo($"/panel/finance/invoices/{id}/edit");
        return Task.CompletedTask;
    }
    protected Task OpenPrintAsync(Guid id)
    {
        Navigation.NavigateTo($"/panel/finance/invoices/{id}/print");
        return Task.CompletedTask;
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _printEnabled = InvoicePrintDocument.IsEnabled(
            await Settings.GetOrNullAsync(SufiFinanceSettings.InvoicePrintEnabled));
    }
    protected async Task ShowDetailsAsync(Guid id) { _selected = await AppService.GetAsync(id); _detailsOpen = true; }
    protected async Task IssueAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["Invoicing:ConfirmIssue"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _selected = await AppService.IssueAsync(id);
            await Message.SuccessAsync(L["Invoicing:Issued"]);
        }, LoadingKeys.Issue);
        await RefreshAsync();
    }
    protected Task OpenCancelAsync(Guid id) { _cancellingId = id; _cancelReason = string.Empty; _cancelOpen = true; return Task.CompletedTask; }
    protected Task CancelAsync() => ExecuteWithLoadingAsync(async () => { if (!_cancellingId.HasValue || string.IsNullOrWhiteSpace(_cancelReason)) { await Message.WarnAsync(L["Invoicing:CancelReasonRequired"]); return; } if (!await Message.ConfirmAsync(L["Invoicing:ConfirmCancel"])) return; _selected = await AppService.GetAsync(_cancellingId.Value); if (!CanCancel(_selected.Status)) { await Message.WarnAsync(L["Invoicing:StateChanged"]); _cancelOpen = false; await RefreshAsync(); return; } _selected = await AppService.CancelAsync(_selected.Id, new CancelInvoiceDto { Reason = _cancelReason.Trim() }); _cancelOpen = false; await Message.SuccessAsync(L["Invoicing:Cancelled"]); await RefreshAsync(); }, LoadingKeys.Cancel);
    protected Task DeleteDraftAsync(Guid id) => ExecuteWithLoadingAsync(async () =>
    {
        if (!await Message.ConfirmAsync(L["Invoicing:ConfirmDeleteDraft"]))
        {
            return;
        }

        var current = await AppService.GetAsync(id);
        if (current.Status != InvoiceStatus.Draft)
        {
            await Message.WarnAsync(L["Invoicing:StateChanged"]);
            await RefreshAsync();
            return;
        }

        await AppService.DeleteDraftAsync(id);
        await Message.SuccessAsync(L["Invoicing:DraftDeleted"]);
        await RefreshAsync();
    }, LoadingKeys.Delete);
    protected Task CloseDetailsAsync() { _detailsOpen = false; return Task.CompletedTask; }
    protected Task OnDetailsOpenChangedAsync(bool value) { _detailsOpen = value; return Task.CompletedTask; }
    protected Task CloseCancelAsync() { _cancelOpen = false; return Task.CompletedTask; }
    protected Task OnCancelOpenChangedAsync(bool value) { _cancelOpen = value; return Task.CompletedTask; }
    protected static bool IsPayable(InvoiceStatus status) => status is InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment;
    protected static bool CanCancel(InvoiceStatus status) => status is InvoiceStatus.Draft or InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment;
    protected static SbColor GetStatusColor(InvoiceStatus status) => status switch { InvoiceStatus.Paid => SbColor.Success, InvoiceStatus.Cancelled or InvoiceStatus.Expired => SbColor.Danger, InvoiceStatus.Draft => SbColor.Muted, _ => SbColor.Warning };

    protected virtual IReadOnlyDictionary<string, string> BuildHooshvareContext()
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_selected != null)
        {
            context[InvoiceOpsHooshvareKeys.Context.InvoiceId] = _selected.Id.ToString();
            context[InvoiceOpsHooshvareKeys.Context.Status] = _selected.Status.ToString();
        }
        else if (!string.IsNullOrWhiteSpace(_status))
        {
            context[InvoiceOpsHooshvareKeys.Context.Status] = _status;
        }

        return context;
    }
}
