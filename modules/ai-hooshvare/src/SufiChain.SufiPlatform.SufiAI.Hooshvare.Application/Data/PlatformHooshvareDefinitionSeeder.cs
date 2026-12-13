using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI.Data;

using System;

using System.Threading;

using System.Threading.Tasks;

using Volo.Abp.Data;

using Volo.Abp.DependencyInjection;

using Volo.Abp.Guids;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class PlatformHooshvareDefinitionSeeder : IPlatformHooshvareDefinitionSeeder

{

    protected IHooshvareDefinitionRepository Repository { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected IDefaultAiWorkspaceSeeder DefaultAiWorkspaceSeeder { get; }

    protected IGuidGenerator GuidGenerator { get; }

    protected IPlatformHooshvareSeedValidator Validator { get; }

    protected ILogger<PlatformHooshvareDefinitionSeeder> Logger { get; }



    public PlatformHooshvareDefinitionSeeder(

        IHooshvareDefinitionRepository repository,

        ICurrentTenant currentTenant,

        IDefaultAiWorkspaceSeeder defaultAiWorkspaceSeeder,

        IGuidGenerator guidGenerator,

        IPlatformHooshvareSeedValidator validator,

        ILogger<PlatformHooshvareDefinitionSeeder> logger)

    {

        Repository = repository;

        CurrentTenant = currentTenant;

        DefaultAiWorkspaceSeeder = defaultAiWorkspaceSeeder;

        GuidGenerator = guidGenerator;

        Validator = validator;

        Logger = logger;

    }



    public virtual async Task SeedAsync(

        PlatformHooshvareSeedDefinition definition,

        DataSeedContext context,

        CancellationToken cancellationToken = default)

    {

        ArgumentNullException.ThrowIfNull(definition);

        ArgumentNullException.ThrowIfNull(context);



        using (CurrentTenant.Change(context.TenantId))

        {

            await Validator.ValidateAsync(definition, cancellationToken);



            var workspaceId = await EnsureDefaultWorkspaceIdAsync(definition.Key, context.TenantId, cancellationToken);

            if (!workspaceId.HasValue)

            {

                Logger.LogWarning(

                    "Default AI workspace is unavailable. Seeding hooshvare '{HooshvareKey}' without a workspace. It stays inactive until an inherited or dedicated workspace is assigned.",

                    definition.Key);

            }



            var existing = await Repository.FindByKeyAsync(definition.Key, context.TenantId, cancellationToken);

            if (existing is { IsDeleted: true })

            {

                Logger.LogWarning(

                    "Skipping seed for soft-deleted hooshvare '{HooshvareKey}'. Restore or hard-delete manually before re-seeding.",

                    definition.Key);

                return;

            }



            if (existing != null)

            {

                var seedApplied = existing.TryApplySeed(definition);

                var workspaceAssigned = AssignWorkspaceWhenUnbound(existing, workspaceId);

                var localizationRestored = false;

                if (!seedApplied

                    && existing.IsStatic

                    && string.IsNullOrWhiteSpace(existing.LocalizationResourceName)

                    && !string.IsNullOrWhiteSpace(definition.LocalizationResourceName))

                {

                    existing.SetLocalizationResourceName(definition.LocalizationResourceName);

                    localizationRestored = true;

                    Logger.LogInformation(

                        "Restored LocalizationResourceName '{Resource}' on platform hooshvare '{HooshvareKey}'.",

                        definition.LocalizationResourceName,

                        definition.Key);

                }



                if (seedApplied || workspaceAssigned || localizationRestored)

                {

                    await Repository.UpdateAsync(existing, autoSave: true, cancellationToken);

                    if (seedApplied)

                    {

                        Logger.LogInformation(

                            "Updated platform hooshvare '{HooshvareKey}' to entity version {EntityVersion}.",

                            definition.Key,

                            existing.EntityVersion);

                    }



                    return;

                }



                Logger.LogDebug(

                    "Hooshvare '{HooshvareKey}' is already at entity version {EntityVersion}; seed version {SeedVersion} skipped.",

                    definition.Key,

                    existing.EntityVersion,

                    definition.EntityVersion);

                return;

            }



            var entity = new HooshvareDefinition(

                GuidGenerator.Create(),

                context.TenantId,

                definition.SourceModule,

                definition.DisplayName,

                definition.Kind,

                definition.Purpose,

                workspaceId ?? Guid.Empty,

                definition.SystemPrompt,

                definition.PersistChatSession,

                definition.IsPublic,

                definition.Key,

                isStatic: true,

                defaultEnabled: definition.DefaultEnabled);



            entity.TryApplySeed(definition);

            AssignWorkspaceWhenUnbound(entity, workspaceId);



            try

            {

                await Repository.InsertAsync(entity, autoSave: true, cancellationToken);

                Logger.LogInformation(

                    "Inserted platform hooshvare '{HooshvareKey}' ({HooshvareId}) at entity version {EntityVersion}.",

                    definition.Key,

                    entity.Id,

                    entity.EntityVersion);

            }

            catch (Exception ex) when (IsDuplicateKeyException(ex))

            {

                Logger.LogWarning(ex, "Hooshvare '{HooshvareKey}' insert raced; applying versioned update.", definition.Key);

                var raced = await Repository.FindByKeyAsync(definition.Key, context.TenantId, cancellationToken);

                if (raced != null)

                {

                    if (raced.TryApplySeed(definition))

                    {

                        await Repository.UpdateAsync(raced, autoSave: true, cancellationToken);

                    }

                }

            }

        }

    }



    protected virtual async Task<Guid?> EnsureDefaultWorkspaceIdAsync(

        string hooshvareKey,

        Guid? tenantId,

        CancellationToken cancellationToken)

    {

        // The parameterless seeder skips an ambient tenant. The seed-context id is the request.
        var workspaceId = tenantId.HasValue
            ? await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync(tenantId, cancellationToken)
            : await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync(cancellationToken);

        if (!workspaceId.HasValue)

        {

            Logger.LogDebug(

                "Default AI workspace is unavailable for hooshvare '{HooshvareKey}'.",

                hooshvareKey);

        }



        return workspaceId;

    }



    protected virtual bool AssignWorkspaceWhenUnbound(HooshvareDefinition entity, Guid? workspaceId)

    {

        if (!workspaceId.HasValue || entity.WorkspaceId != Guid.Empty)

        {

            return false;

        }



        entity.SetWorkspaceId(workspaceId.Value);

        Logger.LogInformation(

            "Assigned workspace '{WorkspaceId}' to unbound hooshvare '{HooshvareKey}'.",

            workspaceId.Value,

            entity.Key);

        return true;

    }



    protected virtual bool IsDuplicateKeyException(Exception exception)

    {

        for (var current = exception; current != null; current = current.InnerException)

        {

            if (current.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)

                || current.Message.Contains("PK_", StringComparison.OrdinalIgnoreCase)

                || current.Message.Contains("IX_", StringComparison.OrdinalIgnoreCase))

            {

                return true;

            }

        }



        return false;

    }

}

