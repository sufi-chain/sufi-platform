using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public interface ITicketIssueTypeAppService : IApplicationService
{
    Task<List<TicketIssueTypeDto>> GetListByProjectAsync(Guid projectId);

    Task<TicketIssueTypeDto> GetAsync(Guid id);

    Task<List<TicketCustomFieldValueDto>> GetCustomFieldSchemaAsync(Guid id);

    Task<List<TicketIssueTypeFormOptionDto>> GetPublishedFormsAsync();

    Task<TicketIssueTypeDto> CreateAsync(SaveTicketIssueTypeInput input);

    Task<TicketIssueTypeDto> UpdateAsync(Guid id, SaveTicketIssueTypeInput input);

    Task DeleteAsync(Guid id);
}
