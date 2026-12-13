using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.ETOs;

[Serializable]
[EventName("SufiFinance.Currency.Activated")]
public class CurrencyActivatedEto : SufiIntegrationEto
{
    public Guid CurrencyId { get; set; }
    public string Code { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Currency.Deactivated")]
public class CurrencyDeactivatedEto : SufiIntegrationEto
{
    public Guid CurrencyId { get; set; }
    public string Code { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.User.Created")]
public class SufiFinanceUserCreatedEto : SufiIntegrationEto
{
    public Guid UserId { get; set; }
}
