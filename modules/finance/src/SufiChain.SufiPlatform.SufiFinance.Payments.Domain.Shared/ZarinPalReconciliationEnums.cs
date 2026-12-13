namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public enum ZarinPalReconciliationBucket
{
    Matched = 0,
    ZarinPalOnly = 1,
    OursOnly = 2,
    AmountMismatch = 3
}

public enum ZarinPalReconciliationStatus
{
    AwaitingUpload = 0,
    Completed = 1
}

public enum ZarinPalReportSource
{
    Api = 0,
    Csv = 1
}

public enum ZarinPalReportRowKind
{
    Captured = 0,
    Reversed = 1,
    Ignored = 2
}
