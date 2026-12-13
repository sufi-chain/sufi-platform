namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

public static class SufiAiHooshvaresFeatures
{
    public const string GroupName = "SufiAI.Hooshvare";
    public const string Enable = GroupName + ".Enable";
    public const string MaxDefinitions = GroupName + ".MaxDefinitions";
    public const string MaxTokensPerTenantPerDay = GroupName + ".MaxTokensPerTenantPerDay";
    public const string Agents = GroupName + ".Agents";
    public const string AgentsDefaultValue = "false";

    /// <summary>Edition ceiling for agent access: ReadOnly, Limited, or Full. Full does not narrow an unset agent.</summary>
    public const string AgentAccessCeiling = GroupName + ".AgentAccessCeiling";
    public const string AgentAccessCeilingDefaultValue = "Full";

    /// <summary>
    /// Host Iran MCP job assistants for one tenant. Off until an edition or a tenant value turns it on.
    /// </summary>
    public const string IranMcp = "SufiAI.IranMcp";

    public const string IranMcpDefaultValue = "false";
}
