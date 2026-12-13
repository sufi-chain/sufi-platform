using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Guidance;

public interface IHelpDeskKbEvidenceMcpAppService : IApplicationService
{
    Task<ArticleEvidenceResultDto> GetArticleEvidenceAsync(GetArticleEvidenceInput input);
}
