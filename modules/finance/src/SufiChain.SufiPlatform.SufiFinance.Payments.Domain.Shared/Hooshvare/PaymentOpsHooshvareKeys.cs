namespace SufiChain.SufiPlatform.SufiFinance.Payments.Hooshvare;

public static class PaymentOpsHooshvareKeys
{
    public const string Key = "SufiFinance:PaymentOps";
    public const string LocalizationResourceName = "SufiFinance";
    public const int EntityVersion = 1;

    public static class Tools
    {
        public const string ListPayments = "finance.list_payments";
        public const string GetPayment = "finance.get_payment";
        public const string ListPaymentAttempts = "finance.list_payment_attempts";
        public const string ListGatewaysMasked = "finance.list_gateways_masked";
    }

    public static class Context
    {
        public const string PaymentId = "paymentId";
        public const string Status = "status";
    }

    public static class Shortcuts
    {
        public const string ExplainPayment = "ExplainPayment";
        public const string ListGateways = "ListGateways";
    }
}
