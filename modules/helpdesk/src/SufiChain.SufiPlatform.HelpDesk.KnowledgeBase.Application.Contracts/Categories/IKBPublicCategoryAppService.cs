using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Menus.Menus;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Categories;

public interface IKBPublicCategoryAppService : IApplicationService
{
    Task<List<PublicMenuItemTreeDto>> GetCategoryTreeAsync(Guid projectId, string languageCode);
}
