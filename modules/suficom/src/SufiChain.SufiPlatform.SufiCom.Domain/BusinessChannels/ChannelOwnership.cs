using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// A channel, queue, team, or bot may be used only inside the tenant that owns it.
/// </summary>
public static class ChannelOwnership
{
    public static void Ensure(Guid? entityTenantId, Guid? currentTenantId, string errorCode)
    {
        if (entityTenantId != currentTenantId)
        {
            throw new BusinessException(errorCode);
        }
    }
}
