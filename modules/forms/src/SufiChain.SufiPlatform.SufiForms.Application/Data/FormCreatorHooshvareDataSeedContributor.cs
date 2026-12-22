using System;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiForms.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Data;

public class FormCreatorHooshvareDataSeedContributor : IDataSeedContributor, ITransientDependency, IPlatformHooshvareSeedSource
{
    private IServiceProvider ServiceProvider { get; }
    private IPlatformHooshvareDefinitionSeeder _seeder => ServiceProvider.GetRequiredService<IPlatformHooshvareDefinitionSeeder>();
    private ILocalizationTextSeeder _localization => ServiceProvider.GetRequiredService<ILocalizationTextSeeder>();
    public FormCreatorHooshvareDataSeedContributor(IServiceProvider serviceProvider) { ServiceProvider = serviceProvider; }

    public virtual IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots()
    {
        var key = SufiFormsHooshvareKeys.FormCreator;
        return
        [
            new PlatformHooshvareSeedSnapshot
            {
                Key = key,
                Texts = FormCreatorHooshvareSeedTexts.Texts,
                Definition = new PlatformHooshvareSeedDefinition
                {
                    Key = key, SourceModule = "SufiForms", Purpose = "FormCreator",
                    RequiredFeatureName = SufiFormsFeatures.Enable,
                    LocalizationResourceName = SufiFormsHooshvareKeys.LocalizationResourceName,
                    DisplayName = BusinessLocalizationKeys.HooshvareDisplayName(key),
                    SystemPrompt = BusinessLocalizationKeys.HooshvareSystemPrompt(key),
                    Kind = HooshvareKind.Copilot, DefaultEnabled = true, IsPublic = false,
                    PersistChatSession = false, EntityVersion = SufiFormsHooshvareKeys.EntityVersion,
                    RequiredContextKeys = ["operation", "definitionId", "phase", "proposal"],
                    RuntimeOptions = new HooshvareRuntimeOptions
                    {
                        UseRag = false, UseMcpTools = true,
                        AllowedMcpToolNames = [SufiFormsHooshvareKeys.Tools.DesignerCatalog,
                            SufiFormsHooshvareKeys.Tools.GetDefinition, SufiFormsHooshvareKeys.Tools.CreateDefinition,
                            SufiFormsHooshvareKeys.Tools.UpdateDefinition]
                    }
                }
            }
        ];
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (ServiceProvider.GetService<IPlatformHooshvareDefinitionSeeder>() is null)
        {
            return;
        }

        foreach (var snapshot in GetSnapshots())
        {
            await PlatformHooshvareLocalizationSeeder.SeedAsync(_localization,
                snapshot.Definition.LocalizationResourceName!, snapshot.Key, snapshot.Texts!, context.TenantId);
            await _seeder.SeedAsync(snapshot.Definition, context);
        }
    }
}
