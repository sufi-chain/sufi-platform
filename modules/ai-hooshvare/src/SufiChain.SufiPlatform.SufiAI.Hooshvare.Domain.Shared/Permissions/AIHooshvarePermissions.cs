namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

public static class AIHooshvarePermissions
{
    public const string GroupName = "SufiAI.Hooshvare";

    public const string Default = GroupName;
    public const string Create = Default + ".Create";
    public const string Edit = Default + ".Edit";
    public const string Delete = Default + ".Delete";
    public const string ManagePrompts = Default + ".ManagePrompts";
    public const string Use = Default + ".Use";
    public const string Agents = Default + ".Agents";
    public const string ViewRuns = Default + ".ViewRuns";
    public const string ViewRawProviderDiagnostics = Default + ".ViewRawProviderDiagnostics";
    public const string Settings = Default + ".Settings";
}
