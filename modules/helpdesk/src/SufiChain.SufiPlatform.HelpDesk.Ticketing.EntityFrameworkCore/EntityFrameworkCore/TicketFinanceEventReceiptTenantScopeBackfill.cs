namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;

/// <summary>
/// Fills <c>TenantScope</c> from the receipt tenant before the unique index is created.
/// A null tenant becomes <see cref="EmptyTenantScope"/>. Rows must not stay on the column default.
/// </summary>
public static class TicketFinanceEventReceiptTenantScopeBackfill
{
    public const string EmptyTenantScope = "00000000-0000-0000-0000-000000000000";

    public const string TableName = "SufiHelpDesk.Ticketing.FinanceEventReceipts";

    public const string Sql =
        "UPDATE \"" + TableName + "\" SET \"TenantScope\" = COALESCE(\"TenantId\", '" + EmptyTenantScope + "')";
}
