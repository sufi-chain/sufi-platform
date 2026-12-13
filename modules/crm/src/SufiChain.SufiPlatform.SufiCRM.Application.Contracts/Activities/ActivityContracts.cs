using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Activities;

public class ActivityDto : AuditedEntityDto<Guid>
{
    public string Subject { get; set; } = string.Empty;
    public string? Body { get; set; }
    public ActivityType Type { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? DealId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? CompanyId { get; set; }
}

public class CreateUpdateActivityDto
{
    public string Subject { get; set; } = string.Empty;
    public string? Body { get; set; }
    public ActivityType Type { get; set; }
    public DateTime? OccurredAt { get; set; }
    public Guid? DealId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? CompanyId { get; set; }
}

public class GetActivitiesInput : PagedAndSortedResultRequestDto
{
    public Guid? DealId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? CompanyId { get; set; }
    public string? Keyword { get; set; }
}

public interface IActivityAppService : IApplicationService
{
    Task<ActivityDto> GetAsync(Guid id);
    Task<PagedResultDto<ActivityDto>> GetListAsync(GetActivitiesInput input);
    Task<ActivityDto> CreateAsync(CreateUpdateActivityDto input);
    Task<ActivityDto> UpdateAsync(Guid id, CreateUpdateActivityDto input);
    Task DeleteAsync(Guid id);
}
