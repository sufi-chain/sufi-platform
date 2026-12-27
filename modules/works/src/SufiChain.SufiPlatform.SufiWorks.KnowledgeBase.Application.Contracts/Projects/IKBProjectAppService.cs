using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public interface IKBProjectAppService : IApplicationService
{
    Task<KBProjectDto> GetAsync(Guid id);
    Task<KBPublicProjectDto> GetPublicAsync(Guid id);
    Task<KBPublicProjectDto> GetDefaultPublicAsync();
    Task<KBPublicProjectDto> GetPublicBySlugAsync(string slug);
    Task<PagedResultDto<KBProjectListDto>> GetListAsync(GetKBProjectsInput input);
}
