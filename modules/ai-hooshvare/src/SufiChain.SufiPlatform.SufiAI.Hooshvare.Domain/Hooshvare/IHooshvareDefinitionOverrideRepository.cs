using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvareDefinitionOverrideRepository :
    IRepository<HooshvareDefinitionOverride, Guid>
{
    Task<HooshvareDefinitionOverride?> FindByHooshvareAsync(
        Guid hooshvareId,
        CancellationToken cancellationToken = default);

    Task HardDeleteByHooshvareAsync(
        Guid hooshvareId,
        Guid? tenantId,
        CancellationToken cancellationToken = default);
}
