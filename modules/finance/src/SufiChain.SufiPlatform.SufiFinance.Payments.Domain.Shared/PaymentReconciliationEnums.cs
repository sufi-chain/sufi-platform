namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public enum PaymentReconciliationBucket
{
    Matched = 0,
    ProviderOnly = 1,
    OursOnly = 2,
    AmountMismatch = 3
}

public enum PaymentReconciliationStatus
{
    AwaitingUpload = 0,
    Completed = 1
}

public enum PaymentReportSource
{
    Api = 0,
    Csv = 1
}

public enum PaymentReportRowKind
{
    Captured = 0,
    Reversed = 1,
    Ignored = 2
}
