using SufiChain.SufiPlatform.Tags.Tags;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Tags;

public interface IKBArticleTagAppService : IApplicationService
{
    Task<List<TagDto>> GetTagsAsync(Guid articleId);

    Task<List<TagDto>> SearchAsync(SearchKBArticleTagsInput input);

    Task<TagDto> CreateTagAsync(CreateKBArticleTagDto input);

    Task SyncTagsAsync(Guid articleId, SyncKBArticleTagsInput input);

    Task AssignAsync(Guid articleId, Guid tagId);

    Task UnassignAsync(Guid articleId, Guid tagId);
}
