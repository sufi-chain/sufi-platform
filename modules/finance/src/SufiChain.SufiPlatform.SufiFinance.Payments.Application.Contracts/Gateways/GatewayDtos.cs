using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class ProviderParameterDescriptorDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public GatewayParameterType Type { get; set; }
    public bool IsRequired { get; set; }
    public bool IsSecret { get; set; }
}

public class ProviderDescriptorDto
{
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public bool SupportsRefund { get; set; }
    public bool IsSandboxOnly { get; set; }
    public List<string> SupportedCurrencyCodes { get; set; } = [];
    public List<ProviderParameterDescriptorDto> Parameters { get; set; } = [];
}

public class GatewayConfigDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public int TimeoutMinutes { get; set; }
    public GatewayEnvironment Environment { get; set; }
    public bool? IsHealthy { get; set; }
    public DateTime? LastHealthCheckAt { get; set; }
    public List<string> SupportedCurrencyCodes { get; set; } = [];
    public Dictionary<string, string?> Parameters { get; set; } = [];
}

public class SaveGatewayConfigDto
{
    [Required]
    [StringLength(SufiFinancePaymentsConsts.GatewayNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(SufiFinancePaymentsConsts.ProviderKeyLength)]
    public string ProviderKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    [Range(1, 1440)]
    public int TimeoutMinutes { get; set; } = SufiFinancePaymentsConsts.DefaultTimeoutMinutes;

    public GatewayEnvironment Environment { get; set; }
    public List<string> SupportedCurrencyCodes { get; set; } = [];
    public Dictionary<string, string?> Parameters { get; set; } = [];

    /// <summary>
    /// Optional secret names the operator chose to remove. A blank secret field keeps the stored value.
    /// </summary>
    public List<string> ClearedParameterNames { get; set; } = [];
}

public class GetGatewayConfigsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public string? ProviderKey { get; set; }
}

public class PaymentCallbackOriginDto
{
    public string Origin { get; set; } = string.Empty;
    public string SampleCallbackUrl { get; set; } = string.Empty;
    public bool UsesVerifiedDomain { get; set; }
}
