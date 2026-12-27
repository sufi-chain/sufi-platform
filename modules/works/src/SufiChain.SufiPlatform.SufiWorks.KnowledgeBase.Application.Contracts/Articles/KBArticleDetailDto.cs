using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleDetailDto : KBArticleDto
{
    public List<KBArticleVersionListDto> Versions { get; set; } = [];
    public List<KBArticleAttachmentDto> Attachments { get; set; } = [];
    public List<KBArticleTranslationDto> Translations { get; set; } = [];
}
