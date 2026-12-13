using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class SufiFinanceRefundNotSupportedException : BusinessException
{
    public SufiFinanceRefundNotSupportedException(string providerKey)
        : base(SufiFinancePaymentsErrorCodes.RefundNotSupported)
    {
        WithData("ProviderKey", providerKey);
    }
}
