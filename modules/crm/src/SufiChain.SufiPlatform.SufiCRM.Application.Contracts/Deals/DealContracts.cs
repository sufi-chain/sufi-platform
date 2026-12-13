using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Deals;

public class DealDto : AuditedEntityDto<Guid>
{
    public string Title { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public Guid? ContactId { get; set; }
    public Guid PipelineId { get; set; }
    public string? PipelineName { get; set; }
    public Guid StageId { get; set; }
    public string? StageName { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DealStatus Status { get; set; }
}

public class CreateUpdateDealDto
{
    public string Title { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? PipelineId { get; set; }
    public Guid? StageId { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DealStatus Status { get; set; } = DealStatus.Open;
}

public class MoveDealStageInput
{
    public Guid StageId { get; set; }
}

public class GetDealsInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
    public Guid? PipelineId { get; set; }
    public Guid? StageId { get; set; }
    public Guid? CompanyId { get; set; }
    public DealStatus? Status { get; set; }
}

public class DealBoardColumnDto
{
    public Guid StageId { get; set; }
    public string StageName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public List<DealDto> Deals { get; set; } = new();
}

public class DealBoardDto
{
    public Guid PipelineId { get; set; }
    public string PipelineName { get; set; } = string.Empty;
    public List<DealBoardColumnDto> Columns { get; set; } = new();
}

public interface IDealAppService : IApplicationService
{
    Task<DealDto> GetAsync(Guid id);
    Task<PagedResultDto<DealDto>> GetListAsync(GetDealsInput input);
    Task<DealBoardDto> GetBoardAsync(Guid pipelineId);
    Task<DealDto> CreateAsync(CreateUpdateDealDto input);
    Task<DealDto> UpdateAsync(Guid id, CreateUpdateDealDto input);
    Task<DealDto> MoveToStageAsync(Guid id, MoveDealStageInput input);
    Task DeleteAsync(Guid id);
}
