using SufiChain.SufiPlatform.Tags.Relations;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Relations;

[ExposeServices(typeof(ITagRelationVocabularyContributor), typeof(HelpDeskRelationVocabularyContributor))]
public class HelpDeskRelationVocabularyContributor : ITagRelationVocabularyContributor, ITransientDependency
{
    public string Scope => "helpdesk.relations";

    public virtual IReadOnlyList<TagRelationVocabularyEntry> GetEntries() => new[]
    {
        new TagRelationVocabularyEntry("documents-resolution-for", HelpDeskRelationEntityTypes.Article, HelpDeskRelationEntityTypes.Ticket),
        new TagRelationVocabularyEntry("related-article", HelpDeskRelationEntityTypes.Article, HelpDeskRelationEntityTypes.Article, isSymmetric: true),
        new TagRelationVocabularyEntry("supersedes-article", HelpDeskRelationEntityTypes.Article, HelpDeskRelationEntityTypes.Article, requiresAcyclicGraph: true),
        new TagRelationVocabularyEntry("duplicate-ticket", HelpDeskRelationEntityTypes.Ticket, HelpDeskRelationEntityTypes.Ticket)
    };
}
