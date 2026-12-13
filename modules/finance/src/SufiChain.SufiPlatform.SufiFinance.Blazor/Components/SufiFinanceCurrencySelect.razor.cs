using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiFinance.Components;

public partial class SufiFinanceCurrencySelect
{
    // sufi-chain#483: the lookup is readable by exchange-rate viewers too, not only by Currencies.Default holders.
    private ISufiFinanceCurrencyLookupAppService Currencies => LazyGetRequiredService(ref _currenciesService);
    private ISufiFinanceCurrencyLookupAppService? _currenciesService;
    private List<CurrencyDto> _currencies = [];
    private string? _loadError;

    [Parameter] public string? Value { get; set; }
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }
    [Parameter] public string? Label { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public bool AllowEmpty { get; set; }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var result = await Currencies.GetActiveListAsync();
            _currencies = result.Items.Where(item => item.IsActive).OrderBy(item => item.Code, StringComparer.Ordinal).ToList();
            _loadError = null;
        }
        catch (AbpAuthorizationException)
        {
            // sufi-chain#483: before, this exception escaped OnInitializedAsync and blanked the whole page.
            _currencies = [];
            _loadError = L["Currencies:LookupNotAllowed"];
        }
        catch (Exception exception) when (!IsIgnorableLifetimeException(exception))
        {
            Logger.LogWarning(exception, "The currency list could not be loaded for the currency picker.");
            _currencies = [];
            _loadError = L["Currencies:LookupFailed"];
        }
    }

    private Task OnChangedAsync(string? value) => ValueChanged.InvokeAsync(value);
}
