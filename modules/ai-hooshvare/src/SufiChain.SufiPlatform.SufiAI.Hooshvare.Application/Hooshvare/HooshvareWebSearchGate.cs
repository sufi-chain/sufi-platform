namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Effective web search = Hooshvare setting AND workspace setting.
/// </summary>
public static class HooshvareWebSearchGate
{
    public static bool Apply(bool hooshvareUseWebSearch, HooshvareWorkspaceBinding? workspace)
    {
        return hooshvareUseWebSearch && (workspace?.UseWebSearch ?? true);
    }
}
