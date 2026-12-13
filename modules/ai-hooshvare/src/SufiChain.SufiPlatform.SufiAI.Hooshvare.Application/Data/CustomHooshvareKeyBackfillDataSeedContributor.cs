using Microsoft.Extensions.Logging;

using Volo.Abp.Data;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class CustomHooshvareKeyBackfillDataSeedContributor : IDataSeedContributor, ITransientDependency

{

    protected IHooshvareDefinitionRepository Repository { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<CustomHooshvareKeyBackfillDataSeedContributor> Logger { get; }



    public CustomHooshvareKeyBackfillDataSeedContributor(

        IHooshvareDefinitionRepository repository,

        ICurrentTenant currentTenant,

        ILogger<CustomHooshvareKeyBackfillDataSeedContributor> logger)

    {

        Repository = repository;

        CurrentTenant = currentTenant;

        Logger = logger;

    }



    public virtual async Task SeedAsync(DataSeedContext context)

    {

        using (CurrentTenant.Change(context.TenantId))

        {

            var legacyDefinitions = (await Repository.GetListAsync(

                    definition => !definition.IsStatic))

                .Where(definition => string.IsNullOrWhiteSpace(definition.Key))

                .ToList();



            foreach (var definition in legacyDefinitions)

            {

                definition.EnsureCustomKey();

                await Repository.UpdateAsync(definition, autoSave: true);

            }



            if (legacyDefinitions.Count > 0)

            {

                Logger.LogInformation(

                    "Assigned stable keys to {Count} legacy custom hooshvares for tenant {TenantId}.",

                    legacyDefinitions.Count,

                    context.TenantId);

            }

        }

    }

}

