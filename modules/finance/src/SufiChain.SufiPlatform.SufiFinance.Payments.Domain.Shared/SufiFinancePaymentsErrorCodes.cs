namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class SufiFinancePaymentsErrorCodes
{
    public const string Namespace = "SufiFinance.Payments";
    public const string InvalidAmount = Namespace + ":InvalidAmount";
    public const string InvalidExpiry = Namespace + ":InvalidExpiry";
    public const string InvalidStateTransition = Namespace + ":InvalidStateTransition";
    public const string GatewayReferenceRequired = Namespace + ":GatewayReferenceRequired";
    public const string VerifiedAmountMismatch = Namespace + ":VerifiedAmountMismatch";
    public const string InvalidGatewayTimeout = Namespace + ":InvalidGatewayTimeout";
    public const string DuplicateGatewayParameter = Namespace + ":DuplicateGatewayParameter";
    public const string UnknownProvider = Namespace + ":UnknownProvider";
    public const string GatewayParameterRequired = Namespace + ":GatewayParameterRequired";
    public const string DuplicateProvider = Namespace + ":DuplicateProvider";
    public const string ProviderKeyMismatch = Namespace + ":ProviderKeyMismatch";
    public const string GatewayEnvironmentNotAllowed = Namespace + ":GatewayEnvironmentNotAllowed";
    public const string RefundNotSupported = Namespace + ":RefundNotSupported";
    public const string InvalidTrackingNumber = Namespace + ":InvalidTrackingNumber";
    public const string AttemptSnapshotRequired = Namespace + ":AttemptSnapshotRequired";
    public const string UnsupportedCurrency = Namespace + ":UnsupportedCurrency";
    public const string InvalidWebhook = Namespace + ":InvalidWebhook";
    public const string CallbackUrlNotHttps = Namespace + ":CallbackUrlNotHttps";
    public const string InvalidPayerRedirectUri = Namespace + ":InvalidPayerRedirectUri";
    public const string DuplicateProviderReference = Namespace + ":DuplicateProviderReference";
    public const string ManualTransferRequired = Namespace + ":ManualTransferRequired";
    public const string RejectReasonRequired = Namespace + ":RejectReasonRequired";
    public const string GatewayTimeoutTooShort = Namespace + ":GatewayTimeoutTooShort";
    public const string ReconciliationReportInvalid = Namespace + ":ReconciliationReportInvalid";
    public const string ZarinPalRecoveryDisabled = Namespace + ":ZarinPalRecoveryDisabled";
}
