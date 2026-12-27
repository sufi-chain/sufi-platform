using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

public interface IHelpDeskKbEvidenceMcpAppService : IApplicationService
{
    Task<ArticleEvidenceResultDto> GetArticleEvidenceAsync(GetArticleEvidenceInput input);
}
