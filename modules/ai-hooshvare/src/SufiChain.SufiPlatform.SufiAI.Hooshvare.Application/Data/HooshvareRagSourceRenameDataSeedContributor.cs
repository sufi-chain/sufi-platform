using Microsoft.Extensions.Logging;

using Volo.Abp.Data;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



/// <summary>
/// Moves bindings stored under <see cref="HooshvareRagSourceNames.LegacyHelpDeskKnowledgeBase"/>
/// to <see cref="HooshvareRagSourceNames.HelpDeskKnowledgeBase"/> so repository lookups by the
/// canonical source keep finding them.
/// </summary>
public class HooshvareRagSourceRenameDataSeedContributor : IDataSeedContributor, ITransientDependency

{

    protected IHooshvareRagProjectBindingRepository Repository { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<HooshvareRagSourceRenameDataSeedContributor> Logger { get; }



    public HooshvareRagSourceRenameDataSeedContributor(

        IHooshvareRagProjectBindingRepository repository,

        ICurrentTenant currentTenant,

        ILogger<HooshvareRagSourceRenameDataSeedContributor> logger)

    {

        Repository = repository;

        CurrentTenant = currentTenant;

        Logger = logger;

    }



    public virtual async Task SeedAsync(DataSeedContext context)

    {

        using (CurrentTenant.Change(context.TenantId))

        {

            var legacyBindings = await Repository.GetListAsync(

                binding => binding.SourceName == HooshvareRagSourceNames.LegacyHelpDeskKnowledgeBase);



            foreach (var binding in legacyBindings)

            {

                var duplicate = await Repository.FindAsync(

                    binding.HooshvareId,

                    binding.ProjectId,

                    HooshvareRagSourceNames.HelpDeskKnowledgeBase);

                if (duplicate != null)

                {

                    await Repository.DeleteAsync(binding, autoSave: true);

                    continue;

                }



                binding.RenameSource(HooshvareRagSourceNames.HelpDeskKnowledgeBase);

                await Repository.UpdateAsync(binding, autoSave: true);

            }



            if (legacyBindings.Count > 0)

            {

                Logger.LogInformation(

                    "Renamed {Count} hooshvare RAG bindings from {LegacySource} to {Source} for tenant {TenantId}.",

                    legacyBindings.Count,

                    HooshvareRagSourceNames.LegacyHelpDeskKnowledgeBase,

                    HooshvareRagSourceNames.HelpDeskKnowledgeBase,

                    context.TenantId);

            }

        }

    }

}
