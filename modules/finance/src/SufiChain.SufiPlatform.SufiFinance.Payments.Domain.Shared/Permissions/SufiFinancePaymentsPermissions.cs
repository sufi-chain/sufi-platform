namespace SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;

public static class SufiFinancePaymentsPermissions
{
    public const string GroupName = "SufiFinance.Payments";
    public const string Default = GroupName;
    public const string Admin = GroupName + ".Admin";
    public const string ManageGateways = GroupName + ".ManageGateways";
    public const string Refund = GroupName + ".Refund";
    public const string Reconcile = GroupName + ".Reconcile";
}
