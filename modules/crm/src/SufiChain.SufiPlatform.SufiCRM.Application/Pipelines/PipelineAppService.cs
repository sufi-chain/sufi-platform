using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCRM.Pipelines;

[Authorize(CrmDealPermissions.Pipelines.Default)]
[RequiresFeature(SufiCrmDealFeatures.Enable)]
public class PipelineAppService : SufiApplicationService, IPipelineAppService
{
    private readonly IRepository<Pipeline, Guid> _pipelines;
    private readonly IRepository<Stage, Guid> _stages;
    private readonly IRepository<Deal, Guid> _deals;

    public PipelineAppService(
        IRepository<Pipeline, Guid> pipelines,
        IRepository<Stage, Guid> stages,
        IRepository<Deal, Guid> deals)
    {
        _pipelines = pipelines;
        _stages = stages;
        _deals = deals;
        LocalizationResource = typeof(CrmResource);
    }

    public virtual async Task<PipelineDto> GetAsync(Guid id)
    {
        return await MapAsync(await _pipelines.GetAsync(id));
    }

    public virtual async Task<PagedResultDto<PipelineDto>> GetListAsync(GetPipelinesInput input)
    {
        var query = await _pipelines.GetQueryableAsync();
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where(x => x.Name.Contains(keyword));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var pipelines = await AsyncExecuter.ToListAsync(
            query.OrderBy(x => x.Name).Skip(input.SkipCount).Take(input.MaxResultCount));
        var items = new List<PipelineDto>(pipelines.Count);
        foreach (var pipeline in pipelines)
        {
            items.Add(await MapAsync(pipeline));
        }

        return new PagedResultDto<PipelineDto>(total, items);
    }

    [Authorize(CrmDealPermissions.Pipelines.Create)]
    public virtual async Task<PipelineDto> CreateAsync(CreateUpdatePipelineDto input)
    {
        EnsureName(input);
        EnsureStages(input);
        if (input.IsDefault)
        {
            await ClearOtherDefaultsAsync(null);
        }

        var pipeline = new Pipeline(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.IsDefault);
        await _pipelines.InsertAsync(pipeline, autoSave: true);
        await ReplaceStagesAsync(pipeline, input.Stages);
        return await MapAsync(pipeline);
    }

    [Authorize(CrmDealPermissions.Pipelines.Edit)]
    public virtual async Task<PipelineDto> UpdateAsync(Guid id, CreateUpdatePipelineDto input)
    {
        EnsureName(input);
        EnsureStages(input);
        var pipeline = await _pipelines.GetAsync(id);
        pipeline.SetName(input.Name);
        if (input.IsDefault)
        {
            await ClearOtherDefaultsAsync(pipeline.Id);
        }

        pipeline.SetDefault(input.IsDefault);
        await _pipelines.UpdateAsync(pipeline, autoSave: true);
        await ReplaceStagesAsync(pipeline, input.Stages);
        return await MapAsync(pipeline);
    }

    [Authorize(CrmDealPermissions.Pipelines.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var deals = await _deals.GetQueryableAsync();
        if (await AsyncExecuter.AnyAsync(deals.Where(x => x.PipelineId == id)))
        {
            throw new BusinessException(CrmErrorCodes.PipelineHasDeals);
        }

        var stages = await _stages.GetQueryableAsync();
        var existing = await AsyncExecuter.ToListAsync(stages.Where(x => x.PipelineId == id));
        if (existing.Count > 0)
        {
            await _stages.DeleteManyAsync(existing, autoSave: true);
        }

        await _pipelines.DeleteAsync(id);
    }

    private static void EnsureName(CreateUpdatePipelineDto input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new BusinessException(CrmErrorCodes.PipelineNameRequired);
        }

        input.Name = input.Name.Trim();
    }

    private static void EnsureStages(CreateUpdatePipelineDto input)
    {
        if (input.Stages is null || input.Stages.All(x => string.IsNullOrWhiteSpace(x.Name)))
        {
            throw new BusinessException(CrmErrorCodes.StagesRequired);
        }
    }

    private async Task ClearOtherDefaultsAsync(Guid? keepId)
    {
        var query = await _pipelines.GetQueryableAsync();
        query = keepId.HasValue
            ? query.Where(x => x.IsDefault && x.Id != keepId.Value)
            : query.Where(x => x.IsDefault);
        var others = await AsyncExecuter.ToListAsync(query);
        foreach (var other in others)
        {
            other.SetDefault(false);
            await _pipelines.UpdateAsync(other, autoSave: true);
        }
    }

    private async Task ReplaceStagesAsync(Pipeline pipeline, IReadOnlyList<StageInput> inputs)
    {
        var named = inputs.Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToList();
        var query = await _stages.GetQueryableAsync();
        var existing = await AsyncExecuter.ToListAsync(query.Where(x => x.PipelineId == pipeline.Id));
        var kept = new HashSet<Guid>();
        for (var index = 0; index < named.Count; index++)
        {
            var input = named[index];
            var stage = input.Id.HasValue ? existing.FirstOrDefault(x => x.Id == input.Id.Value) : null;
            if (stage is null)
            {
                stage = new Stage(GuidGenerator.Create(), CurrentTenant.Id, pipeline.Id, input.Name, index);
                await _stages.InsertAsync(stage, autoSave: true);
            }
            else
            {
                stage.SetName(input.Name);
                stage.SetSortOrder(index);
                await _stages.UpdateAsync(stage, autoSave: true);
            }

            kept.Add(stage.Id);
        }

        foreach (var stage in existing.Where(x => !kept.Contains(x.Id)))
        {
            var deals = await _deals.GetQueryableAsync();
            if (await AsyncExecuter.AnyAsync(deals.Where(x => x.StageId == stage.Id)))
            {
                throw new BusinessException(CrmErrorCodes.StageHasDeals);
            }

            await _stages.DeleteAsync(stage, autoSave: true);
        }
    }

    private async Task<PipelineDto> MapAsync(Pipeline pipeline)
    {
        var query = await _stages.GetQueryableAsync();
        var stages = await AsyncExecuter.ToListAsync(
            query.Where(x => x.PipelineId == pipeline.Id).OrderBy(x => x.SortOrder));
        return new PipelineDto
        {
            Id = pipeline.Id,
            Name = pipeline.Name,
            IsDefault = pipeline.IsDefault,
            CreationTime = pipeline.CreationTime,
            CreatorId = pipeline.CreatorId,
            LastModificationTime = pipeline.LastModificationTime,
            LastModifierId = pipeline.LastModifierId,
            Stages = stages.Select(x => new StageDto
            {
                Id = x.Id,
                PipelineId = x.PipelineId,
                Name = x.Name,
                SortOrder = x.SortOrder
            }).ToList()
        };
    }
}
