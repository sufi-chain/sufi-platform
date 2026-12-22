using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Data;

/// <summary>
/// Disables leftover <c>SufiHelpDesk:OperatorAssist</c> rows after the definition stopped seeding.
/// Does not hard-delete: usage and context rows keep the hooshvare id.
/// </summary>
public class HelpDeskOperatorAssistRetirementDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;
    protected ICurrentTenant CurrentTenant { get; }
    protected ILogger<HelpDeskOperatorAssistRetirementDataSeedContributor> Logger { get; }

    public HelpDeskOperatorAssistRetirementDataSeedContributor(
        IServiceProvider serviceProvider,
        ICurrentTenant currentTenant,
        ILogger<HelpDeskOperatorAssistRetirementDataSeedContributor> logger)
    {
        _serviceProvider = serviceProvider;
        CurrentTenant = currentTenant;
        Logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        var repository = _serviceProvider.GetService<IHooshvareDefinitionRepository>();
        if (repository is null)
        {
            return;
        }

        using (CurrentTenant.Change(context.TenantId))
        {
            var existing = await repository.FindByKeyAsync(
                HelpDeskOperatorAssistHooshvareKeys.Key,
                context.TenantId);

            if (existing == null || existing.IsDeleted || !existing.IsEnabled)
            {
                return;
            }

            existing.Disable();
            await repository.UpdateAsync(existing, autoSave: true);

            Logger.LogInformation(
                "Disabled retired hooshvare '{HooshvareKey}' ({HooshvareId}) for tenant {TenantId}.",
                existing.Key,
                existing.Id,
                context.TenantId);
        }
    }
}
