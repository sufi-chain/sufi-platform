using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectAppService : IApplicationService
{
    Task<HelpDeskProjectDto> GetAsync(Guid id);
    Task<PagedResultDto<HelpDeskProjectListDto>> GetListAsync(GetHelpDeskProjectsInput input);
    Task<HelpDeskProjectDto> CreateAsync(CreateHelpDeskProjectDto input);
    Task<HelpDeskProjectDto> UpdateAsync(Guid id, UpdateHelpDeskProjectDto input);
    Task<HelpDeskProjectDto> SetActiveAsync(Guid id, bool isActive);
    Task<HelpDeskProjectDto> SetKnowledgeBasePublicAsync(Guid id, SetHelpDeskKnowledgeBasePublicInput input);
    Task DeleteAsync(Guid id);
    Task<HelpDeskProjectDto> AddLanguageAsync(Guid id, HelpDeskProjectLanguageDto input);
    Task<HelpDeskProjectDto> RemoveLanguageAsync(Guid id, string languageCode);
    Task<HelpDeskProjectDto> SetDefaultLanguageAsync(Guid id, string languageCode);
}
