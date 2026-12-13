using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Pipelines;

public class StageDto : EntityDto<Guid>
{
    public Guid PipelineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class StageInput
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class PipelineDto : AuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public List<StageDto> Stages { get; set; } = new();
}

public class CreateUpdatePipelineDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public List<StageInput> Stages { get; set; } = new();
}

public class GetPipelinesInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
}

public interface IPipelineAppService : IApplicationService
{
    Task<PipelineDto> GetAsync(Guid id);
    Task<PagedResultDto<PipelineDto>> GetListAsync(GetPipelinesInput input);
    Task<PipelineDto> CreateAsync(CreateUpdatePipelineDto input);
    Task<PipelineDto> UpdateAsync(Guid id, CreateUpdatePipelineDto input);
    Task DeleteAsync(Guid id);
}
