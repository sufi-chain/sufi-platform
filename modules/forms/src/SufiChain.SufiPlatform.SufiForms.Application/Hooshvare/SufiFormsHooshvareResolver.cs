using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

/// <summary>
/// Resolves the runtime <c>HooshvareId</c> and definition for a SufiForms hooshvare key for the
/// current tenant. Delegates directly to the platform resolver (no per-tenant setting overrides).
/// </summary>
public class SufiFormsHooshvareResolver : ITransientDependency
{
    protected IPlatformHooshvareResolver PlatformResolver { get; }

    public SufiFormsHooshvareResolver(IPlatformHooshvareResolver platformResolver)
    {
        PlatformResolver = platformResolver;
    }

    public virtual Task<Guid> ResolveRuntimeIdAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        return PlatformResolver.GetRuntimeIdByKeyAsync(hooshvareKey, cancellationToken);
    }

    public virtual Task<PlatformHooshvareRuntimeDto> ResolveRuntimeDefinitionAsync(
        string hooshvareKey,
        CancellationToken cancellationToken = default)
    {
        return PlatformResolver.GetRuntimeDefinitionByKeyAsync(hooshvareKey, cancellationToken);
    }
}
