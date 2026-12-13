using System;

using System.Threading;

using System.Threading.Tasks;

using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    public interface IPlatformHooshvareResolver : ITransientDependency

    {

        Task<Guid> GetRuntimeIdByKeyAsync(string hooshvareKey, CancellationToken cancellationToken = default);



        /// <summary>

        /// Returns the runtime id when the definition exists, is not deleted, and is available.

        /// Returns <see cref="Guid.Empty"/> when the definition is missing, disabled, or feature-gated.

        /// </summary>

        Task<Guid> TryGetRuntimeIdByKeyAsync(string hooshvareKey, CancellationToken cancellationToken = default);



        Task<PlatformHooshvareRuntimeDto> GetRuntimeDefinitionByKeyAsync(string hooshvareKey, CancellationToken cancellationToken = default);



        /// <summary>

        /// Finds a definition by key if it exists and is not deleted.

        /// Does not require the hooshvare to be enabled or feature-gated (for seed/assignment wiring).

        /// </summary>

        Task<PlatformHooshvareRuntimeDto?> FindDefinitionByKeyAsync(

            string hooshvareKey,

            CancellationToken cancellationToken = default);

    }

}

