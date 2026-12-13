using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

public class HooshvareKnowledgeIndexJobArgs
{
    public Guid? TenantId { get; set; }

    public Guid HooshvareId { get; set; }

    public Guid FileId { get; set; }

    public bool ForceReconvert { get; set; }
}

/// <summary>
/// Converts and indexes one knowledge file outside the upload request, because PDF and image
/// conversion can take minutes (vision model calls per page).
/// </summary>
public class HooshvareKnowledgeIndexJob : AsyncBackgroundJob<HooshvareKnowledgeIndexJobArgs>, ITransientDependency
{
    protected HooshvareKnowledgeIndexer Indexer { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public HooshvareKnowledgeIndexJob(
        HooshvareKnowledgeIndexer indexer,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager)
    {
        Indexer = indexer;
        CurrentTenant = currentTenant;
        UnitOfWorkManager = unitOfWorkManager;
    }

    public override async Task ExecuteAsync(HooshvareKnowledgeIndexJobArgs args)
    {
        using (CurrentTenant.Change(args.TenantId))
        {
            // Non-transactional so the Processing status is visible to the library UI during long conversions.
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            await Indexer.ProcessAsync(args.HooshvareId, args.FileId, args.ForceReconvert);
            await uow.CompleteAsync();
        }
    }
}
