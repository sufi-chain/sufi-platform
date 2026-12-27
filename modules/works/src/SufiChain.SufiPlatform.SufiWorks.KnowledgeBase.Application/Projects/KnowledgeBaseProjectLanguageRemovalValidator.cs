using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class KnowledgeBaseProjectLanguageRemovalValidator : IHelpDeskProjectLanguageRemovalValidator, ITransientDependency
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IFeatureChecker _featureChecker;

    public KnowledgeBaseProjectLanguageRemovalValidator(
        IKBArticleRepository articleRepository,
        IFeatureChecker featureChecker)
    {
        _articleRepository = articleRepository;
        _featureChecker = featureChecker;
    }

    public virtual async Task ValidateAsync(Guid projectId, string languageCode)
    {
        if (!await _featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase))
        {
            return;
        }

        var articles = await _articleRepository.GetListAsync(includeDetails: false);
        if (articles.Any(x => x.ProjectId == projectId && x.Translations.Any(t => string.Equals(t.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotRemoveLanguageWithArticles)
                .WithData("ProjectId", projectId)
                .WithData("LanguageCode", languageCode);
        }
    }
}
