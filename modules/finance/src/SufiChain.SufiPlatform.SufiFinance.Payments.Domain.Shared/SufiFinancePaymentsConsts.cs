namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class SufiFinancePaymentsConsts
{
    public const int CurrencyCodeLength = 8;
    public const int ProviderKeyLength = 128;
    public const int GatewayNameLength = 128;
    public const int IdempotencyKeyLength = 128;
    public const int CallbackTokenLength = 128;
    public const int PublicOriginLength = 256;
    public const int GatewayReferenceLength = 256;
    public const int LinkedEntityTypeLength = 64;
    public const int FailureReasonLength = 512;
    public const int RedirectUriLength = 2048;
    public const int ProviderCodeLength = 128;
    public const int ProviderReferenceLength = 256;
    public const int CardHashLength = 128;
    public const int MaskedCardPanLength = 32;
    public const int SnapshotLength = 16000;
    public const int ParameterNameLength = 128;
    public const int ParameterValueLength = 8000;
    public const int ManualTransferReferenceLength = 256;
    public const int ManualReceiptNoteLength = 1024;
    public const int DefaultTimeoutMinutes = 20;

    /// <summary>Query key the result page uses to load a payment. It is not a status.</summary>
    public const string ResultTrackingQueryParameter = "tracking";

    /// <summary>Value shown in the gateway editor in place of a stored secret.</summary>
    public const string MaskedGatewaySecret = "********";
}
