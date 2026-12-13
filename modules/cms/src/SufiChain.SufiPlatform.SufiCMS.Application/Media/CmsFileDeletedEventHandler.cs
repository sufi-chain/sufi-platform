using SufiChain.SufiPlatform.FileManager.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>Drops usage rows for deleted cms-media files (the event Id is the file Id).</summary>
public class CmsFileDeletedEventHandler : IDistributedEventHandler<FileDeletedEto>, ITransientDependency
{
    protected ICmsMediaUsageRepository UsageRepository { get; }
    protected ICurrentTenant CurrentTenant { get; }

    public CmsFileDeletedEventHandler(ICmsMediaUsageRepository usageRepository, ICurrentTenant currentTenant)
    {
        UsageRepository = usageRepository;
        CurrentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(FileDeletedEto eventData)
    {
        if (!string.Equals(eventData.StructureKey, CMSConsts.MediaStructureKey, StringComparison.Ordinal))
        {
            return;
        }

        using (CurrentTenant.Change(eventData.TenantId))
        {
            var usages = await UsageRepository.GetListByFileAsync(eventData.Id);
            if (usages.Count > 0)
            {
                await UsageRepository.DeleteManyAsync(usages);
            }
        }
    }
}
