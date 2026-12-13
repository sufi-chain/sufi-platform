using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin;

public partial class InvoiceEditor : SufiFinanceInvoicingComponentBase
{
    private const string ListRoute = "/panel/finance/invoices";

    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Parameter] public Guid? InvoiceId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    private IAdminInvoiceAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminInvoiceAppService? _appService;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;
    private TimeZoneInfo _timeZone = UserTimeZoneDisplay.DefaultZone;
    private CreateInvoiceDto _edit = NewEdit();
    private Guid? _customerUserId;
    private DateOnly? _dueDate;
    private Guid? _editingId;
    private InvoiceDto? _saved;
    private string? _loadKey;
    private int _loadVersion;
    private bool _ready;
    private bool _loadFailed;
    private bool _left;
    private Guid? _skipNextLoadId;
    private bool _linesEditable = true;
    private decimal _previewVatPercent = 10m;
    private InvoiceEditorSkipLoad? _skipLoad;

    protected override async Task OnParametersSetAsync()
    {
        var skip = SkipLoad();
        if (InvoiceId.HasValue && (InvoiceId == _skipNextLoadId || InvoiceId == skip?.Id))
        {
            _skipNextLoadId = null;
            if (skip != null)
            {
                skip.Id = null;
            }

            _loadKey = InvoiceId.Value.ToString("N");
            PageLayout.Title = L["Invoicing:Edit"];
            return;
        }

        var key = InvoiceId?.ToString("N") ?? "new";
        if (key == _loadKey)
        {
            return;
        }

        _loadKey = key;
        _timeZone = UserTimeZoneDisplay.Resolve(await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
        await LoadVatPreviewAsync();
        var version = ++_loadVersion;
        var isCreate = !InvoiceId.HasValue;
        PageLayout.Title = isCreate ? L["Invoicing:Create"] : L["Invoicing:Edit"];
        _ready = false;
        _loadFailed = false;
        _left = false;

        if (isCreate)
        {
            _editingId = null;
            _edit = NewEdit();
            _customerUserId = null;
            _dueDate = null;
            _saved = null;
            _linesEditable = true;
            _ready = true;
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var item = await AppService.GetAsync(InvoiceId!.Value);
            if (version != _loadVersion)
            {
                return;
            }

            if (item.Status != InvoiceStatus.Draft)
            {
                _left = true;
                await Message.WarnAsync(L["Invoicing:StateChanged"]);
                Navigation.NavigateTo(ListRoute);
                return;
            }

            _linesEditable = true;
            _editingId = item.Id;
            _customerUserId = item.CustomerUserId;
            _dueDate = item.DueDate.HasValue ? UserTimeZoneDisplay.LocalDate(item.DueDate.Value, _timeZone) : null;
            _edit = new CreateInvoiceDto
            {
                CustomerUserId = item.CustomerUserId,
                CurrencyCode = item.CurrencyCode,
                Description = item.Description,
                Notes = item.Notes,
                ExternalReference = item.ExternalReference,
                DueDate = item.DueDate,
                LineItems = item.LineItems
                    .OrderBy(line => line.SortOrder)
                    .Select(line => new CreateInvoiceLineItemDto
                    {
                        Description = line.Description,
                        Quantity = line.Quantity,
                        UnitPrice = line.UnitPrice,
                        TaxRate = line.TaxRate,
                        ProductCode = line.ProductCode,
                        Unit = line.Unit
                    })
                    .ToList()
            };
            _saved = null;
            _ready = true;
        }, LoadingKeys.Load);

        if (version == _loadVersion && !_ready && !_left)
        {
            _loadFailed = true;
        }
    }

    private void ReturnToList()
    {
        Navigation.NavigateTo(ListRoute);
    }

    private Task OnCustomerChangedAsync(Guid? value)
    {
        _customerUserId = value;
        return Task.CompletedTask;
    }

    private Task OnCurrencyChangedAsync(string? value)
    {
        _edit.CurrencyCode = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (_customerUserId is null
            || string.IsNullOrWhiteSpace(_edit.CurrencyCode)
            || _edit.LineItems.Count == 0
            || _edit.LineItems.Any(line => string.IsNullOrWhiteSpace(line.Description) || line.Quantity <= 0 || line.UnitPrice < 0))
        {
            await Message.WarnAsync(L["Invoicing:InvalidInvoice"]);
            return;
        }

        _edit.CustomerUserId = _customerUserId.Value;
        _edit.CurrencyCode = _edit.CurrencyCode.Trim().ToUpperInvariant();
        _edit.DueDate = _dueDate.HasValue ? UserTimeZoneDisplay.EndOfLocalDayAsUtc(_dueDate.Value, _timeZone) : null;
        var created = !_editingId.HasValue;
        _saved = created
            ? await AppService.CreateAsync(_edit)
            : await AppService.UpdateAsync(_editingId!.Value, CopyToUpdate(_edit));
        _editingId = _saved.Id;
        PageLayout.Title = L["Invoicing:Edit"];
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        if (created)
        {
            _skipNextLoadId = _saved.Id;
            var createdSkip = SkipLoad();
            if (createdSkip != null)
            {
                createdSkip.Id = _saved.Id;
            }

            Navigation.NavigateTo($"{ListRoute}/{_saved.Id}/edit", replace: true);
        }
    }, LoadingKeys.Save);

    private string DraftVatPreview =>
        $"{FormatVatPercent(_previewVatPercent)} · {L["Invoicing:VatAppliedAtIssue"]}";

    private InvoiceEditorSkipLoad? SkipLoad() => LazyGetService(ref _skipLoad);

    private async Task LoadVatPreviewAsync()
    {
        var enabled = await Settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled);
        if (string.Equals(enabled, "false", StringComparison.OrdinalIgnoreCase))
        {
            _previewVatPercent = 0m;
            return;
        }

        var raw = await Settings.GetOrNullAsync(SufiFinanceSettings.VatPercent);
        _previewVatPercent = decimal.TryParse(raw, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var percent)
            ? percent
            : 10m;
    }

    private Task AddLineAsync()
    {
        _edit.LineItems.Add(new CreateInvoiceLineItemDto { Quantity = 1 });
        return Task.CompletedTask;
    }

    private Task RemoveLineAsync(int index)
    {
        if (index >= 0 && index < _edit.LineItems.Count)
        {
            _edit.LineItems.RemoveAt(index);
        }

        return Task.CompletedTask;
    }

    private static CreateInvoiceDto NewEdit() => new()
    {
        CurrencyCode = "IRR",
        LineItems = [new CreateInvoiceLineItemDto { Quantity = 1 }]
    };

    private static UpdateInvoiceDto CopyToUpdate(CreateInvoiceDto source) => new()
    {
        CustomerUserId = source.CustomerUserId,
        CurrencyCode = source.CurrencyCode,
        Description = source.Description,
        Notes = source.Notes,
        ExternalReference = source.ExternalReference,
        DueDate = source.DueDate,
        LineItems = source.LineItems
    };
}
