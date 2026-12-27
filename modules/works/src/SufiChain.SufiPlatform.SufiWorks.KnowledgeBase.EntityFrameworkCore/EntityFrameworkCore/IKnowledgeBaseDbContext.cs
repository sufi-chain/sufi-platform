using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore;

[ConnectionStringName(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName)]
public interface IKnowledgeBaseDbContext : IEfCoreDbContext
{
    DbSet<KBArticle> Articles { get; }
    DbSet<KBArticleTranslation> ArticleTranslations { get; }
    DbSet<KBArticleVersion> ArticleVersions { get; }
    DbSet<KBArticleAttachment> ArticleAttachments { get; }
}
