using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvareDefinitionRepository : IRepository<HooshvareDefinition, Guid>
{
    Task<HooshvareDefinition?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<HooshvareDefinition?> FindByKeyAsync(string key, Guid? tenantId, CancellationToken cancellationToken = default);

    Task HardDeleteByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
}
