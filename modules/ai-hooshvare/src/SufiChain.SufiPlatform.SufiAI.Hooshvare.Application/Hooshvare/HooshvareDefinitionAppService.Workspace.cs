using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public partial class HooshvareDefinitionAppService
{
    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task<ReassignHooshvareWorkspaceResultDto> ReassignWorkspaceAsync(
        ReassignHooshvareWorkspaceInput input)
    {
        var binding = await WorkspaceResolver.ResolveAsync(input.TargetWorkspaceId);
        if (!binding.IsActive)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidWorkspace)
                .WithData("WorkspaceId", input.TargetWorkspaceId);
        }

        var sourceWorkspaceId = input.SourceWorkspaceId is Guid source && source != Guid.Empty
            ? source
            : (Guid?)null;
        if (sourceWorkspaceId == input.TargetWorkspaceId)
        {
            return new ReassignHooshvareWorkspaceResultDto();
        }

        var definitions = await AsyncExecuter.ToListAsync(await Repository.GetQueryableAsync());
        var overrides = await AsyncExecuter.ToListAsync(await OverrideRepository.GetQueryableAsync());
        var overrideByHooshvareId = overrides
            .GroupBy(definitionOverride => definitionOverride.HooshvareId)
            .ToDictionary(group => group.Key, group => group.First());

        var updatedCount = 0;
        foreach (var definition in definitions)
        {
            overrideByHooshvareId.TryGetValue(definition.Id, out var definitionOverride);
            if (!MatchesReassignSource(definition, definitionOverride, sourceWorkspaceId, input.TargetWorkspaceId))
            {
                continue;
            }

            if (definition.WorkspaceId != input.TargetWorkspaceId)
            {
                definition.SetWorkspaceId(input.TargetWorkspaceId);
                definition.SetModelSelectionPolicy(definition.AllowUserModelSelection, Array.Empty<Guid>());
                await Repository.UpdateAsync(definition, autoSave: true);
            }

            if (definitionOverride != null)
            {
                await MoveOverrideWorkspaceAsync(definition, definitionOverride, input.TargetWorkspaceId);
            }

            updatedCount++;
        }

        return new ReassignHooshvareWorkspaceResultDto
        {
            UpdatedCount = updatedCount
        };
    }

    protected virtual bool MatchesReassignSource(
        HooshvareDefinition definition,
        HooshvareDefinitionOverride? definitionOverride,
        Guid? sourceWorkspaceId,
        Guid targetWorkspaceId)
    {
        var overrideWorkspaceId = TryReadOverrideWorkspaceId(definitionOverride);
        if (sourceWorkspaceId.HasValue)
        {
            return definition.WorkspaceId == sourceWorkspaceId.Value
                || overrideWorkspaceId == sourceWorkspaceId.Value;
        }

        return definition.WorkspaceId != targetWorkspaceId
            || (overrideWorkspaceId.HasValue && overrideWorkspaceId.Value != targetWorkspaceId);
    }

    protected virtual Guid? TryReadOverrideWorkspaceId(HooshvareDefinitionOverride? definitionOverride)
    {
        if (definitionOverride == null)
        {
            return null;
        }

        try
        {
            return EffectiveConfigurationResolver.Deserialize(definitionOverride.ConfigurationJson).WorkspaceId;
        }
        catch (BusinessException)
        {
            return null;
        }
    }

    protected virtual async Task MoveOverrideWorkspaceAsync(
        HooshvareDefinition definition,
        HooshvareDefinitionOverride definitionOverride,
        Guid targetWorkspaceId)
    {
        HooshvareEditableConfigurationDto current;
        try
        {
            current = EffectiveConfigurationResolver.Deserialize(definitionOverride.ConfigurationJson);
        }
        catch (BusinessException)
        {
            return;
        }

        if (current.WorkspaceId == targetWorkspaceId)
        {
            return;
        }

        current.WorkspaceId = targetWorkspaceId;
        var fingerprint = EffectiveConfigurationResolver.Fingerprint(
            EffectiveConfigurationResolver.FromDefinition(definition));
        definitionOverride.SetConfiguration(
            EffectiveConfigurationResolver.Serialize(current),
            definition.EntityVersion,
            fingerprint);
        await OverrideRepository.UpdateAsync(definitionOverride, autoSave: true);
    }
}
