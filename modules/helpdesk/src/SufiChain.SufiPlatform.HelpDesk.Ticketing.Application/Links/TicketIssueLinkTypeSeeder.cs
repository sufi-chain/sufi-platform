using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public class TicketIssueLinkTypeSeeder : ITransientDependency
{
    private readonly ITicketIssueLinkTypeRepository _types;
    private readonly IGuidGenerator _guidGenerator;

    public TicketIssueLinkTypeSeeder(ITicketIssueLinkTypeRepository types, IGuidGenerator guidGenerator)
    {
        _types = types;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task EnsureAsync(Guid? tenantId, CancellationToken cancellationToken = default)
    {
        foreach (var seed in TicketIssueLinkTypeCatalog.SystemTypes)
        {
            if (await _types.FindByKeyAsync(seed.Key, cancellationToken) != null)
            {
                continue;
            }

            await _types.InsertAsync(
                new TicketIssueLinkType(
                    _guidGenerator.Create(),
                    tenantId,
                    seed.Key,
                    seed.OutwardName,
                    seed.InwardName,
                    isSystem: true,
                    seed.IsSymmetric),
                autoSave: true,
                cancellationToken: cancellationToken);
        }
    }
}
