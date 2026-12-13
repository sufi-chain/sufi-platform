using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>Current tenant's public site label and verified custom domain. The host site has neither.</summary>
public interface ICmsTenantPublicHostSource
{
    Task<CmsTenantPublicHost> GetCurrentAsync();
}

public sealed class CmsTenantPublicHost
{
    public string? Label { get; init; }

    public string? CustomDomain { get; init; }
}
