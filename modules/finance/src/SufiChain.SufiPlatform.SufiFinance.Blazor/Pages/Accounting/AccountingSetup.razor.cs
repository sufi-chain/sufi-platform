using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Pages.Accounting;

public partial class AccountingSetup : SufiFinanceComponentBase
{
    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
        public const string Post = "post";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IChartOfAccountsAppService Charts => LazyGetRequiredService(ref _chartsService);
    private IChartOfAccountsAppService? _chartsService;
    private IDimensionAppService Dimensions => LazyGetRequiredService(ref _dimensionsService);
    private IDimensionAppService? _dimensionsService;
    private IFiscalYearAppService Years => LazyGetRequiredService(ref _yearsService);
    private IFiscalYearAppService? _yearsService;
    private IJournalAppService Journals => LazyGetRequiredService(ref _journalsService);
    private IJournalAppService? _journalsService;
    private IJournalEntryAppService Entries => LazyGetRequiredService(ref _entriesService);
    private IJournalEntryAppService? _entriesService;

    private List<ChartOfAccountsDto> _charts = [];
    private List<DimensionDto> _dimensions = [];
    private List<FiscalYearDto> _years = [];
    private List<JournalDto> _journals = [];
    private List<AccountDto> _accounts = [];
    private List<FiscalPeriodDto> _periods = [];
    private List<EntryLineRow> _entryLines = [];

    private bool _chartOpen;
    private bool _accountOpen;
    private bool _dimensionOpen;
    private bool _valueOpen;
    private bool _yearOpen;
    private bool _periodOpen;
    private bool _journalOpen;
    private bool _entryOpen;
    private Guid? _chartId;
    private Guid? _dimensionId;
    private Guid? _yearId;
    private Guid? _draftId;
    private DateOnly? _yearStart;
    private DateOnly? _yearEnd;
    private DateOnly? _periodStart;
    private DateOnly? _periodEnd;
    private DateOnly? _entryDate;
    private CreateChartOfAccountsDto _chart = new();
    private AddAccountDto _account = new();
    private CreateDimensionDto _dimension = new();
    private AddDimensionValueDto _dimensionValue = new();
    private CreateFiscalYearDto _year = new();
    private AddFiscalPeriodDto _period = new();
    private CreateJournalDto _journal = new();
    private CreateJournalEntryDto _entry = new();

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:SufiFinance.Accounting.Setup"];
        await LoadAsync();
    }

    protected Task RefreshAsync() => ExecuteWithLoadingAsync(LoadAsync, LoadingKeys.Load);

    private async Task LoadAsync()
    {
        var query = new GetAccountingListInput { MaxResultCount = 100, Sorting = "Name" };
        _charts = (await Charts.GetListAsync(query)).Items.ToList();
        _dimensions = (await Dimensions.GetListAsync(query)).Items.ToList();
        _years = (await Years.GetListAsync(new GetAccountingListInput { MaxResultCount = 100, Sorting = "StartDate DESC" })).Items.ToList();
        _journals = (await Journals.GetListAsync(query)).Items.ToList();
    }

    protected Task OpenChartAsync() { _chart = new() { BaseCurrencyCode = "IRR" }; _chartOpen = true; return Task.CompletedTask; }
    protected Task OnChartCurrencyChangedAsync(string? value) { _chart.BaseCurrencyCode = value ?? string.Empty; return Task.CompletedTask; }
    protected Task SaveChartAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!await RequireFieldsAsync(!string.IsNullOrWhiteSpace(_chart.Name) && !string.IsNullOrWhiteSpace(_chart.BaseCurrencyCode))) return;
        await Charts.CreateAsync(_chart);
        _chartOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenAccountAsync(ChartOfAccountsDto chart) { _chartId = chart.Id; _account = new() { IsPostingAllowed = true }; _accountOpen = true; return Task.CompletedTask; }
    protected Task OnAccountTypeChangedAsync(AccountType value) { _account.Type = value; return Task.CompletedTask; }
    protected Task SaveAccountAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var chartId = _chartId;
        var accountReady = chartId is not null && !string.IsNullOrWhiteSpace(_account.Code) && !string.IsNullOrWhiteSpace(_account.Name);
        if (!await RequireFieldsAsync(accountReady) || chartId is null) return;
        await Charts.AddAccountAsync(chartId.Value, _account);
        _accountOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenDimensionAsync() { _dimension = new(); _dimensionOpen = true; return Task.CompletedTask; }
    protected Task SaveDimensionAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!await RequireFieldsAsync(!string.IsNullOrWhiteSpace(_dimension.Code) && !string.IsNullOrWhiteSpace(_dimension.Name))) return;
        await Dimensions.CreateAsync(_dimension);
        _dimensionOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenDimensionValueAsync(DimensionDto dimension) { _dimensionId = dimension.Id; _dimensionValue = new(); _valueOpen = true; return Task.CompletedTask; }
    protected Task SaveValueAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var dimensionId = _dimensionId;
        var valueReady = dimensionId is not null && !string.IsNullOrWhiteSpace(_dimensionValue.Code) && !string.IsNullOrWhiteSpace(_dimensionValue.Name);
        if (!await RequireFieldsAsync(valueReady) || dimensionId is null) return;
        await Dimensions.AddValueAsync(dimensionId.Value, _dimensionValue);
        _valueOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenYearAsync() { _year = new(); _yearStart = null; _yearEnd = null; _yearOpen = true; return Task.CompletedTask; }
    protected Task SaveYearAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var yearStart = _yearStart;
        var yearEnd = _yearEnd;
        var yearReady = !string.IsNullOrWhiteSpace(_year.Name) && yearStart is not null && yearEnd is not null;
        if (!await RequireFieldsAsync(yearReady) || yearStart is null || yearEnd is null) return;
        _year.StartDate = yearStart.Value.ToDateTime(TimeOnly.MinValue);
        _year.EndDate = yearEnd.Value.ToDateTime(TimeOnly.MaxValue);
        await Years.CreateAsync(_year);
        _yearOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenPeriodAsync(FiscalYearDto year) { _yearId = year.Id; _period = new(); _periodStart = null; _periodEnd = null; _periodOpen = true; return Task.CompletedTask; }
    protected Task SavePeriodAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var yearId = _yearId;
        var periodStart = _periodStart;
        var periodEnd = _periodEnd;
        var periodReady = yearId is not null && !string.IsNullOrWhiteSpace(_period.Name) && periodStart is not null && periodEnd is not null;
        if (!await RequireFieldsAsync(periodReady) || yearId is null || periodStart is null || periodEnd is null) return;
        _period.StartDate = periodStart.Value.ToDateTime(TimeOnly.MinValue);
        _period.EndDate = periodEnd.Value.ToDateTime(TimeOnly.MaxValue);
        await Years.AddPeriodAsync(yearId.Value, _period);
        _periodOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenJournalAsync() { _journal = new(); _journalOpen = true; return Task.CompletedTask; }
    protected Task SaveJournalAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!await RequireFieldsAsync(!string.IsNullOrWhiteSpace(_journal.Code) && !string.IsNullOrWhiteSpace(_journal.Name))) return;
        await Journals.CreateAsync(_journal);
        _journalOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        await LoadAsync();
    }, LoadingKeys.Save);

    protected Task OpenEntryAsync()
    {
        _draftId = null;
        _entryDate = DateOnly.FromDateTime(DateTime.Today);
        _entryLines = [new EntryLineRow(), new EntryLineRow()];
        _accounts = [];
        _periods = [];
        _entry = new CreateJournalEntryDto
        {
            CurrencyCode = "IRR",
            BaseCurrencyCode = "IRR",
            SourceType = "Manual",
            SourceId = Guid.NewGuid().ToString("N"),
            EntryDate = DateTime.Today
        };
        _entryOpen = true;
        return Task.CompletedTask;
    }

    protected Task AddEntryLineAsync()
    {
        if (_draftId is null) _entryLines.Add(new EntryLineRow());
        return Task.CompletedTask;
    }

    protected async Task OnEntryChartChangedAsync(Guid value)
    {
        _entry.ChartOfAccountsId = value;
        var chart = value == Guid.Empty ? null : await Charts.GetAsync(value);
        _accounts = chart?.Accounts ?? [];
        if (!string.IsNullOrWhiteSpace(chart?.BaseCurrencyCode))
        {
            _entry.CurrencyCode = chart.BaseCurrencyCode;
            _entry.BaseCurrencyCode = chart.BaseCurrencyCode;
        }
    }

    protected Task OnEntryJournalChangedAsync(Guid value) { _entry.JournalId = value; return Task.CompletedTask; }

    protected async Task OnEntryYearChangedAsync(Guid value)
    {
        _entry.FiscalYearId = value;
        _entry.FiscalPeriodId = Guid.Empty;
        var year = value == Guid.Empty ? null : await Years.GetAsync(value);
        _periods = year?.Periods ?? [];
    }

    protected Task OnEntryPeriodChangedAsync(Guid value) { _entry.FiscalPeriodId = value; return Task.CompletedTask; }
    protected Task OnEntryCurrencyChangedAsync(string? value)
    {
        var code = value ?? string.Empty;
        _entry.CurrencyCode = code;
        _entry.BaseCurrencyCode = code;
        return Task.CompletedTask;
    }

    private Task OnLineAccountChangedAsync(EntryLineRow line, Guid value) { line.AccountId = value; return Task.CompletedTask; }

    protected Task SaveEntryAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var lines = _entryLines.Where(line => line.AccountId != Guid.Empty).ToList();
        var headerReady = _entryDate is not null
            && !string.IsNullOrWhiteSpace(_entry.EntryNumber)
            && !string.IsNullOrWhiteSpace(_entry.CurrencyCode)
            && _entry.ChartOfAccountsId != Guid.Empty
            && _entry.JournalId != Guid.Empty
            && _entry.FiscalYearId != Guid.Empty
            && _entry.FiscalPeriodId != Guid.Empty;
        var linesReady = lines.Count >= 2 && lines.All(line => (line.DebitAmount > 0m) != (line.CreditAmount > 0m));
        if (!headerReady || !linesReady)
        {
            await Message.WarnAsync(L["Accounting:InvalidEntry"]);
            return;
        }

        _entry.EntryDate = _entryDate!.Value.ToDateTime(TimeOnly.MinValue);
        _entry.BaseCurrencyCode = _entry.CurrencyCode;
        _entry.Lines = lines.Select(line => new JournalEntryLineInput
        {
            AccountId = line.AccountId,
            DebitAmount = line.DebitAmount,
            CreditAmount = line.CreditAmount,
            BaseDebitAmount = line.DebitAmount,
            BaseCreditAmount = line.CreditAmount,
            Description = line.Description
        }).ToList();
        var draft = await Entries.CreateDraftAsync(_entry);
        _draftId = draft.Id;
        await Message.SuccessAsync(L["Accounting:DraftSaved"]);
    }, LoadingKeys.Save);

    protected Task PostEntryAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (_draftId is null) return;
        await Entries.PostAsync(_draftId.Value);
        _entryOpen = false;
        await Message.SuccessAsync(L["Accounting:Posted"]);
    }, LoadingKeys.Post);

    protected Task CloseChartAsync() { _chartOpen = false; return Task.CompletedTask; }
    protected Task OnChartOpenChangedAsync(bool value) { _chartOpen = value; return Task.CompletedTask; }
    protected Task CloseAccountAsync() { _accountOpen = false; return Task.CompletedTask; }
    protected Task OnAccountOpenChangedAsync(bool value) { _accountOpen = value; return Task.CompletedTask; }
    protected Task CloseDimensionAsync() { _dimensionOpen = false; return Task.CompletedTask; }
    protected Task OnDimensionOpenChangedAsync(bool value) { _dimensionOpen = value; return Task.CompletedTask; }
    protected Task CloseValueAsync() { _valueOpen = false; return Task.CompletedTask; }
    protected Task OnValueOpenChangedAsync(bool value) { _valueOpen = value; return Task.CompletedTask; }
    protected Task CloseYearAsync() { _yearOpen = false; return Task.CompletedTask; }
    protected Task OnYearOpenChangedAsync(bool value) { _yearOpen = value; return Task.CompletedTask; }
    protected Task ClosePeriodAsync() { _periodOpen = false; return Task.CompletedTask; }
    protected Task OnPeriodOpenChangedAsync(bool value) { _periodOpen = value; return Task.CompletedTask; }
    protected Task CloseJournalAsync() { _journalOpen = false; return Task.CompletedTask; }
    protected Task OnJournalOpenChangedAsync(bool value) { _journalOpen = value; return Task.CompletedTask; }
    protected Task CloseEntryAsync() { _entryOpen = false; return Task.CompletedTask; }
    protected Task OnEntryOpenChangedAsync(bool value) { _entryOpen = value; return Task.CompletedTask; }

    private async Task<bool> RequireFieldsAsync(bool valid)
    {
        if (valid) return true;
        await Message.WarnAsync(L["Accounting:RequiredFields"]);
        return false;
    }

    private sealed class EntryLineRow
    {
        public Guid AccountId { get; set; }
        public decimal DebitAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
