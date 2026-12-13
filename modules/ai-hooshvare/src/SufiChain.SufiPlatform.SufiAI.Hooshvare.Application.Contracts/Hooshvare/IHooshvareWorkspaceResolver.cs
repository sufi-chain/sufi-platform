using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{
    public interface IHooshvareWorkspaceResolver : ITransientDependency
    {
        Task<HooshvareWorkspaceBinding?> FindAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves many workspace ids in one catalog pass. Missing or empty ids
        /// map to <c>null</c> without throwing, so admin lists stay available.
        /// </summary>
        Task<IReadOnlyDictionary<Guid, HooshvareWorkspaceBinding?>> FindManyAsync(
            IEnumerable<Guid> workspaceIds,
            CancellationToken cancellationToken = default);

        Task<HooshvareWorkspaceBinding> ResolveAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);
    }
}

