using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Published organization-unit lookup the records API can resolve for every tenant
/// when Forms is on. An existing form or record with these keys is left unchanged.
/// </summary>
public class SupportDeskLookupFixtureDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    public const string OrganizationUnitDisplayName = "Support desk";
    public const string FormKey = "support-desk";
    public const string FieldName = "department";
    public const string ExternalReference = "support-desk-fixture";

    protected IOrganizationUnitRepository OrganizationUnits { get; }
    protected OrganizationUnitManager OrganizationUnitManager { get; }
    protected IFormDefinitionRepository FormDefinitions { get; }
    protected FormDefinitionManager FormDefinitionManager { get; }
    protected IFormRecordRepository FormRecords { get; }
    protected FormRecordManager FormRecordManager { get; }
    protected IFeatureChecker FeatureChecker { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }

    public SupportDeskLookupFixtureDataSeedContributor(
        IOrganizationUnitRepository organizationUnits,
        OrganizationUnitManager organizationUnitManager,
        IFormDefinitionRepository formDefinitions,
        FormDefinitionManager formDefinitionManager,
        IFormRecordRepository formRecords,
        FormRecordManager formRecordManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator)
    {
        OrganizationUnits = organizationUnits;
        OrganizationUnitManager = organizationUnitManager;
        FormDefinitions = formDefinitions;
        FormDefinitionManager = formDefinitionManager;
        FormRecords = formRecords;
        FormRecordManager = formRecordManager;
        FeatureChecker = featureChecker;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context.TenantId))
        {
            if (!await FeatureChecker.IsEnabledAsync(SufiFormsFeatures.Enable))
            {
                return;
            }

            var unit = await EnsureOrganizationUnitAsync();
            var definition = await EnsureFormAsync(context.TenantId);
            if (definition.FindField(FieldName)?.FieldType != FormFieldType.OrganizationUnitLookup
                || definition.PublishState != FormPublishState.Published)
            {
                return;
            }

            var existing = await FormRecords.GetByExternalReferenceAsync(FormKey, ExternalReference);
            if (existing.Count > 0)
            {
                return;
            }

            var record = await FormRecordManager.CreateAsync(
                definition,
                new Dictionary<string, object?> { [FieldName] = unit.Id },
                context.TenantId,
                sourceModule: "SufiForms",
                externalReference: ExternalReference);
            await FormRecords.InsertAsync(record, autoSave: true);
        }
    }

    protected virtual async Task<OrganizationUnit> EnsureOrganizationUnitAsync()
    {
        var existing = await OrganizationUnits.GetAsync(OrganizationUnitDisplayName);
        if (existing != null)
        {
            return existing;
        }

        var created = await OrganizationUnitManager.CreateAsync(
            OrganizationUnitDisplayName,
            id: GuidGenerator.Create());
        await OrganizationUnits.InsertAsync(created, autoSave: true);
        return created;
    }

    protected virtual async Task<FormDefinition> EnsureFormAsync(Guid? tenantId)
    {
        var existing = await FormDefinitions.FindByKeyAsync(FormKey, includeDetails: true);
        if (existing != null)
        {
            return existing;
        }

        var definition = await FormDefinitionManager.CreateAsync(
            FormKey,
            "Support desk",
            "Support desk",
            tenantId);
        definition.AddField(new FormField(
            GuidGenerator.Create(),
            FieldName,
            FormFieldType.OrganizationUnitLookup,
            "Department",
            isRequired: true,
            isIndexable: true));
        definition.SetAllowAnonymousPublic(true);
        await FormDefinitionManager.PublishAsync(definition);
        await FormDefinitions.InsertAsync(definition, autoSave: true);
        return definition;
    }
}
