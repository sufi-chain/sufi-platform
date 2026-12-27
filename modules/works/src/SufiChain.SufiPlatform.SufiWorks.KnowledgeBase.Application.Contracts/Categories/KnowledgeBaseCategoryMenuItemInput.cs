using System.ComponentModel.DataAnnotations;
using Volo.Abp.Validation;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;

/// <summary>
/// Name and slug limits for a knowledge-base category menu item.
/// Shared menu columns stay wider; this input is what the category dialog and API validate.
/// </summary>
public class KnowledgeBaseCategoryMenuItemInput
{
    [Required]
    [DynamicStringLength(typeof(KnowledgeBaseConsts), nameof(KnowledgeBaseConsts.CategoryNameMaximumLength))]
    public string DisplayName { get; set; } = string.Empty;

    [DynamicStringLength(typeof(KnowledgeBaseConsts), nameof(KnowledgeBaseConsts.CategorySlugMaximumLength))]
    public string? Slug { get; set; }
}
