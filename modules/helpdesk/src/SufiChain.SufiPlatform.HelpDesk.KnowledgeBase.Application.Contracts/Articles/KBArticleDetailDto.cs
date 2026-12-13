using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Files;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KBArticleDetailDto : KBArticleDto
{
    public List<KBArticleVersionListDto> Versions { get; set; } = [];
    public List<KBArticleAttachmentDto> Attachments { get; set; } = [];
    public List<KBArticleTranslationDto> Translations { get; set; } = [];
}
