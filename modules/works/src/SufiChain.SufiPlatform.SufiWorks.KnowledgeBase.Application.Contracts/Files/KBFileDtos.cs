using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

public class KBFileUploadInput
{
    public Guid ArticleId { get; set; }

    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = [];

    [Required]
    public string MimeType { get; set; } = string.Empty;

    public string? Alt { get; set; }
}

/// <summary>
/// Links an already-uploaded File Manager item to a knowledge-base article.
/// </summary>
public class KBFileAttachExistingInput
{
    [Required]
    public Guid ArticleId { get; set; }

    [Required]
    public Guid FileId { get; set; }
}

public class KBFileImportInput
{
    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = [];

    [Required]
    public string MimeType { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }
}

public class KBImportedFileDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Markdown { get; set; } = string.Empty;
}

public class KBArticleAttachmentDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public DateTime AttachedAt { get; set; }
    public string? Url { get; set; }
}
