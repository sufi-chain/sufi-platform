using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCRM.Deals;

[Authorize(CrmDealPermissions.Deals.Default)]
[RequiresFeature(SufiCrmDealFeatures.Enable)]
public class DealAppService : SufiApplicationService, IDealAppService
{
    private readonly IRepository<Deal, Guid> _deals;
    private readonly IRepository<Pipeline, Guid> _pipelines;
    private readonly IRepository<Stage, Guid> _stages;
    private readonly IRepository<Company, Guid> _companies;
    private readonly IDistributedEventBus _distributedEventBus;

    public DealAppService(
        IRepository<Deal, Guid> deals,
        IRepository<Pipeline, Guid> pipelines,
        IRepository<Stage, Guid> stages,
        IRepository<Company, Guid> companies,
        IDistributedEventBus distributedEventBus)
    {
        _deals = deals;
        _pipelines = pipelines;
        _stages = stages;
        _companies = companies;
        _distributedEventBus = distributedEventBus;
        LocalizationResource = typeof(CrmResource);
    }

    public virtual async Task<DealDto> GetAsync(Guid id)
    {
        return (await MapAsync(new List<Deal> { await _deals.GetAsync(id) })).Single();
    }

    public virtual async Task<PagedResultDto<DealDto>> GetListAsync(GetDealsInput input)
    {
        var query = await FilterAsync(input);
        var total = await AsyncExecuter.CountAsync(query);
        var deals = await AsyncExecuter.ToListAsync(
            query.OrderByDescending(x => x.CreationTime).Skip(input.SkipCount).Take(input.MaxResultCount));
        return new PagedResultDto<DealDto>(total, await MapAsync(deals));
    }

    public virtual async Task<DealBoardDto> GetBoardAsync(Guid pipelineId)
    {
        var pipeline = await _pipelines.GetAsync(pipelineId);
        var stages = await AsyncExecuter.ToListAsync(
            (await _stages.GetQueryableAsync()).Where(x => x.PipelineId == pipelineId).OrderBy(x => x.SortOrder));
        var deals = await AsyncExecuter.ToListAsync(
            (await _deals.GetQueryableAsync()).Where(x => x.PipelineId == pipelineId && x.Status == DealStatus.Open));
        var mapped = await MapAsync(deals);
        return new DealBoardDto
        {
            PipelineId = pipeline.Id,
            PipelineName = pipeline.Name,
            Columns = stages.Select(stage => new DealBoardColumnDto
            {
                StageId = stage.Id,
                StageName = stage.Name,
                SortOrder = stage.SortOrder,
                Deals = mapped.Where(x => x.StageId == stage.Id).ToList()
            }).ToList()
        };
    }

    [Authorize(CrmDealPermissions.Deals.Create)]
    public virtual async Task<DealDto> CreateAsync(CreateUpdateDealDto input)
    {
        var (pipeline, stage) = await ResolvePlacementAsync(input.PipelineId, input.StageId, currentPipelineId: null);
        var deal = new Deal(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Title,
            pipeline.Id,
            stage.Id,
            input.CompanyId,
            input.ContactId,
            input.Amount,
            input.Currency);
        deal.SetStatus(input.Status);
        await _deals.InsertAsync(deal, autoSave: true);
        await _distributedEventBus.PublishAsync(new DealCreatedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = deal.TenantId,
            OccurredAt = Clock.Now,
            EventVersion = 1,
            Source = CrmConsts.ModuleName,
            SourceId = deal.Id.ToString(),
            DealId = deal.Id,
            Title = deal.Title,
            CompanyId = deal.CompanyId,
            PipelineId = deal.PipelineId,
            StageId = deal.StageId
        });
        return (await MapAsync(new List<Deal> { deal })).Single();
    }

    [Authorize(CrmDealPermissions.Deals.Edit)]
    public virtual async Task<DealDto> UpdateAsync(Guid id, CreateUpdateDealDto input)
    {
        var deal = await _deals.GetAsync(id);
        var fromStageId = deal.StageId;
        var (pipeline, stage) = await ResolvePlacementAsync(input.PipelineId ?? deal.PipelineId, input.StageId ?? deal.StageId, deal.PipelineId);
        deal.SetTitle(input.Title);
        deal.SetRelations(input.CompanyId, input.ContactId);
        deal.SetAmount(input.Amount, input.Currency);
        deal.SetStatus(input.Status);
        deal.MoveTo(pipeline.Id, stage.Id);
        await _deals.UpdateAsync(deal, autoSave: true);
        if (fromStageId != deal.StageId)
        {
            await PublishStageChangedAsync(deal, fromStageId);
        }

        return (await MapAsync(new List<Deal> { deal })).Single();
    }

    [Authorize(CrmDealPermissions.Deals.Edit)]
    public virtual async Task<DealDto> MoveToStageAsync(Guid id, MoveDealStageInput input)
    {
        var deal = await _deals.GetAsync(id);
        var fromStageId = deal.StageId;
        if (fromStageId == input.StageId)
        {
            return (await MapAsync(new List<Deal> { deal })).Single();
        }

        var stage = await _stages.GetAsync(input.StageId);
        if (stage.PipelineId != deal.PipelineId)
        {
            throw new BusinessException(CrmErrorCodes.StageNotInPipeline);
        }

        deal.MoveTo(deal.PipelineId, stage.Id);
        await _deals.UpdateAsync(deal, autoSave: true);
        await PublishStageChangedAsync(deal, fromStageId);
        return (await MapAsync(new List<Deal> { deal })).Single();
    }

    [Authorize(CrmDealPermissions.Deals.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _deals.DeleteAsync(id);
    }

    private async Task<IQueryable<Deal>> FilterAsync(GetDealsInput input)
    {
        var query = await _deals.GetQueryableAsync();
        if (input.PipelineId.HasValue)
        {
            query = query.Where(x => x.PipelineId == input.PipelineId);
        }

        if (input.StageId.HasValue)
        {
            query = query.Where(x => x.StageId == input.StageId);
        }

        if (input.CompanyId.HasValue)
        {
            query = query.Where(x => x.CompanyId == input.CompanyId);
        }

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where(x => x.Title.Contains(keyword));
        }

        return query;
    }

    private async Task<(Pipeline Pipeline, Stage Stage)> ResolvePlacementAsync(Guid? pipelineId, Guid? stageId, Guid? currentPipelineId)
    {
        Pipeline pipeline;
        if (pipelineId.HasValue)
        {
            pipeline = await _pipelines.GetAsync(pipelineId.Value);
        }
        else
        {
            var pipelines = await _pipelines.GetQueryableAsync();
            pipeline = await AsyncExecuter.FirstOrDefaultAsync(pipelines.Where(x => x.IsDefault))
                ?? await AsyncExecuter.FirstOrDefaultAsync(pipelines.OrderBy(x => x.CreationTime))
                ?? throw new BusinessException(CrmErrorCodes.PipelineRequired);
        }

        Stage stage;
        if (stageId.HasValue && (currentPipelineId is null || pipeline.Id == currentPipelineId || pipelineId.HasValue))
        {
            stage = await _stages.GetAsync(stageId.Value);
        }
        else
        {
            var stages = await _stages.GetQueryableAsync();
            stage = await AsyncExecuter.FirstOrDefaultAsync(
                stages.Where(x => x.PipelineId == pipeline.Id).OrderBy(x => x.SortOrder))
                ?? throw new BusinessException(CrmErrorCodes.StagesRequired);
        }

        if (stage.PipelineId != pipeline.Id)
        {
            throw new BusinessException(CrmErrorCodes.StageNotInPipeline);
        }

        return (pipeline, stage);
    }

    private async Task PublishStageChangedAsync(Deal deal, Guid fromStageId)
    {
        await _distributedEventBus.PublishAsync(new DealStageChangedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = deal.TenantId,
            OccurredAt = Clock.Now,
            EventVersion = 1,
            Source = CrmConsts.ModuleName,
            SourceId = deal.Id.ToString(),
            DealId = deal.Id,
            PipelineId = deal.PipelineId,
            FromStageId = fromStageId,
            ToStageId = deal.StageId
        });
    }

    private async Task<List<DealDto>> MapAsync(List<Deal> deals)
    {
        var companyIds = deals.Where(x => x.CompanyId.HasValue).Select(x => x.CompanyId!.Value).Distinct().ToList();
        var pipelineIds = deals.Select(x => x.PipelineId).Distinct().ToList();
        var stageIds = deals.Select(x => x.StageId).Distinct().ToList();
        var companies = companyIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _companies.GetListAsync(x => companyIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name);
        var pipelines = (await _pipelines.GetListAsync(x => pipelineIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name);
        var stages = (await _stages.GetListAsync(x => stageIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name);
        return deals.Select(deal => new DealDto
        {
            Id = deal.Id,
            Title = deal.Title,
            CompanyId = deal.CompanyId,
            CompanyName = deal.CompanyId.HasValue && companies.TryGetValue(deal.CompanyId.Value, out var companyName) ? companyName : null,
            ContactId = deal.ContactId,
            PipelineId = deal.PipelineId,
            PipelineName = pipelines.TryGetValue(deal.PipelineId, out var pipelineName) ? pipelineName : null,
            StageId = deal.StageId,
            StageName = stages.TryGetValue(deal.StageId, out var stageName) ? stageName : null,
            Amount = deal.Amount,
            Currency = deal.Currency,
            Status = deal.Status,
            CreationTime = deal.CreationTime,
            CreatorId = deal.CreatorId,
            LastModificationTime = deal.LastModificationTime,
            LastModifierId = deal.LastModifierId
        }).ToList();
    }
}
