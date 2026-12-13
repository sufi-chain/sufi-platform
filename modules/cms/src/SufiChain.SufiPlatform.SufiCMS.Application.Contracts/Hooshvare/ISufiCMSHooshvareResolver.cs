using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare

{
    /// <summary>
    /// Resolves the runtime hooshvare id/definition for a CMS hooshvare key, honoring the per-tenant
    /// setting override. Implemented in the Application layer; consumed by the authoring UI.
    /// </summary>
    public interface ISufiCMSHooshvareResolver
    {
        Task<Guid> ResolveRuntimeIdAsync(string hooshvareKey, CancellationToken cancellationToken = default);
        Task<PlatformHooshvareRuntimeDto> ResolveRuntimeDefinitionAsync(string hooshvareKey, CancellationToken cancellationToken = default);
    }
}

