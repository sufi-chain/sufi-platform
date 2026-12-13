using System;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public class ChatUsageWalletContext
{
    public Guid? WalletId { get; set; }

    public string? WalletProviderName { get; set; }

    public string? BillingSubjectType { get; set; }

    public string? BillingSubjectId { get; set; }

    public bool IsChargeRequired { get; set; }

    public string? Currency { get; set; }
}
