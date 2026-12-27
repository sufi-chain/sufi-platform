using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore;

[ConnectionStringName(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName)]
public class KnowledgeBaseDbContext : AbpDbContext<KnowledgeBaseDbContext>, IKnowledgeBaseDbContext
{
    public DbSet<KBArticle> Articles { get; set; } = null!;
    public DbSet<KBArticleTranslation> ArticleTranslations { get; set; } = null!;
    public DbSet<KBArticleVersion> ArticleVersions { get; set; } = null!;
    public DbSet<KBArticleAttachment> ArticleAttachments { get; set; } = null!;

    public KnowledgeBaseDbContext(DbContextOptions<KnowledgeBaseDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureKnowledgeBase();
    }
}
