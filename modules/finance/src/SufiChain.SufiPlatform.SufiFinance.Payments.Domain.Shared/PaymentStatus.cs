namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public enum PaymentStatus
{
    Created,
    Redirected,
    Verifying,
    Completed,
    Failed,
    Expired,
    Refunded,
    RefundRequested,
    /// <summary>
    /// Bank-transfer instructions were issued. The payer may submit a reference,
    /// and an admin confirms or rejects the transfer. This state is not expired
    /// by the short online-gateway timeout.
    /// </summary>
    PendingManual
}
