namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Shared contract for the offline bank-transfer provider. The provider project,
/// the payment application service, and the payer UI all use these keys.
/// </summary>
public static class ManualPaymentProviderConsts
{
    public const string ProviderKey = "Manual";
    public const string TransportType = "Instructions";

    public const string DecisionParameter = "Decision";
    public const string ApprovalDecision = "Approve";
    public const string RejectionDecision = "Reject";
    public const string TransferReferenceParameter = "TransferReference";

    public const string BankNameParameter = "BankName";
    public const string AccountHolderParameter = "AccountHolder";
    public const string IbanParameter = "Iban";
    public const string InstructionsParameter = "Instructions";
    public const string TrackingNumberParameter = "TrackingNumber";
    public const string AmountParameter = "Amount";
    public const string CurrencyCodeParameter = "CurrencyCode";
}
