using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeRateDto : EntityDto<Guid>
{
    public string FromCurrency { get; set; } = string.Empty;
    public string ToCurrency { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
    public DateTime ObservedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsManual { get; set; }
    public string? Notes { get; set; }
    public bool IsFresh { get; set; }
}

public class ProviderConfigurationDto : EntityDto<Guid>
{
    public string ProviderKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Name { get => DisplayName; set => DisplayName = value; }
    public ExchangeProviderKind ProviderKind { get; set; }
    public ExchangeProviderKind Kind { get => ProviderKind; set => ProviderKind = value; }
    public bool IsActive { get; set; }
    public int Priority { get; set; }
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string BaseUrl { get => ApiBaseUrl; set => ApiBaseUrl = value; }
    public string? MaskedSettings { get; set; }
    public List<string> SupportedPairs { get; set; } = [];
    public int RefreshMinutes { get; set; }
    public int MaxRateAgeMinutes { get; set; }
    public DateTime? LastSuccessfulRefresh { get; set; }
    public DateTime? LastSuccessAt { get => LastSuccessfulRefresh; set => LastSuccessfulRefresh = value; }
    public DateTime? LastTestedAt { get; set; }
    public bool? LastTestSucceeded { get; set; }
    public string? LastError { get; set; }
    public int ConsecutiveFailures { get; set; }
}

public class ConversionQuoteDto
{
    public Guid QuoteId { get; set; }
    public string FromCurrency { get; set; } = string.Empty;
    public string ToCurrency { get; set; } = string.Empty;
    public decimal SourceAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal ResultAmount { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
    public DateTime ObservedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Precision { get; set; }
    public IReadOnlyList<string> Path { get; set; } = [];
}

public class GetExchangeRatesInput : PagedAndSortedResultRequestDto
{
    public string? FromCurrency { get; set; }
    public string? ToCurrency { get; set; }
    public string? ProviderKey { get; set; }
    public bool? IsManual { get; set; }
    public bool? IsFresh { get; set; }
}

public class GetProviderConfigurationsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public ExchangeProviderKind? ProviderKind { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateConversionQuoteDto
{
    [Required, StringLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength)]
    public string FromCurrency { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength)]
    public string ToCurrency { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.00000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Range(0, 18)]
    public int Precision { get; set; } = 2;
}

public class CreateManualExchangeRateDto
{
    [Required, StringLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength)]
    public string FromCurrency { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength)]
    public string ToCurrency { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.000000000000000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Rate { get; set; }

    public DateTime ExpiresAt { get; set; }

    [StringLength(SufiFinanceExchangeRatesConsts.NotesLength)]
    public string? Notes { get; set; }
}

public class UpdateManualExchangeRateDto
{
    [Range(typeof(decimal), "0.000000000000000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Rate { get; set; }

    public DateTime ExpiresAt { get; set; }

    [StringLength(SufiFinanceExchangeRatesConsts.NotesLength)]
    public string? Notes { get; set; }
}

public class CreateProviderConfigurationDto
{
    [Required, StringLength(SufiFinanceExchangeRatesConsts.ProviderKeyLength)]
    public string ProviderKey { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceExchangeRatesConsts.NameLength)]
    public string DisplayName { get; set; } = string.Empty;
    public string Name { get => DisplayName; set => DisplayName = value; }

    public ExchangeProviderKind ProviderKind { get; set; }
    public ExchangeProviderKind Kind { get => ProviderKind; set => ProviderKind = value; }
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; }

    [StringLength(SufiFinanceExchangeRatesConsts.UrlLength)]
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string BaseUrl { get => ApiBaseUrl; set => ApiBaseUrl = value; }

    [StringLength(SufiFinanceExchangeRatesConsts.SettingsLength)]
    public string? Settings { get; set; }
    public List<string> SupportedPairs { get; set; } = [];
    public int RefreshMinutes { get; set; } = 5;
    public int MaxRateAgeMinutes { get; set; } = 15;
}

public class UpdateProviderConfigurationDto
{
    [Required, StringLength(SufiFinanceExchangeRatesConsts.NameLength)]
    public string DisplayName { get; set; } = string.Empty;
    public string Name { get => DisplayName; set => DisplayName = value; }

    public bool IsActive { get; set; }
    public int Priority { get; set; }

    [StringLength(SufiFinanceExchangeRatesConsts.UrlLength)]
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string BaseUrl { get => ApiBaseUrl; set => ApiBaseUrl = value; }

    [StringLength(SufiFinanceExchangeRatesConsts.SettingsLength)]
    public string? Settings { get; set; }
    public List<string> SupportedPairs { get; set; } = [];
    public int RefreshMinutes { get; set; } = 5;
    public int MaxRateAgeMinutes { get; set; } = 15;
}

public class ProviderOperationResultDto
{
    public bool Success { get; set; }
    public int ImportedRateCount { get; set; }
    public DateTime CheckedAt { get; set; }
    public string? Error { get; set; }
}
