using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.Menus.Caching;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;

/// <summary>
/// Applies the knowledge-base category name and slug limits on the menu item API the project settings screen calls.
/// Other menus keep the wider menu-column limits.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IMenuItemAppService))]
public class KnowledgeBaseCategoryMenuItemAppService : MenuItemAppService
{
    private readonly IMenuRepository _menus;
    private readonly IMenuItemRepository _items;
    private readonly IStringLocalizer<KnowledgeBaseResource> _localizer;

    public KnowledgeBaseCategoryMenuItemAppService(
        IMenuRepository menuRepository,
        IMenuItemRepository menuItemRepository,
        MenuManager menuManager,
        IDistributedCache<MenuTreeCacheItem> treeCache,
        IDistributedCache<MenuCacheItem> menuCache,
        MenuLabelLocalization labels,
        MenuBusinessLocalizationService businessLocalization,
        IStringLocalizer<KnowledgeBaseResource> localizer,
        Volo.Abp.Authorization.Permissions.IPermissionDefinitionManager permissionDefinitionManager)
        : base(menuRepository, menuItemRepository, menuManager, treeCache, menuCache, labels, businessLocalization, permissionDefinitionManager)
    {
        _menus = menuRepository;
        _items = menuItemRepository;
        _localizer = localizer;
    }

    public override async Task<MenuItemDto> CreateAsync(CreateMenuItemDto input)
    {
        await EnsureCategoryLimitsAsync(input.MenuId, input.DisplayName, input.Slug);
        return await base.CreateAsync(input);
    }

    public override async Task<MenuItemDto> UpdateAsync(Guid id, UpdateMenuItemDto input)
    {
        var item = await _items.GetAsync(id);
        await EnsureCategoryLimitsAsync(item.MenuId, input.DisplayName, input.Slug);
        return await base.UpdateAsync(id, input);
    }

    protected virtual async Task EnsureCategoryLimitsAsync(Guid menuId, string? displayName, string? slug)
    {
        var menu = await _menus.FindAsync(menuId);
        if (menu == null || !KnowledgeBaseCategoryLimits.Applies(menu.ContextType, menu.Name))
        {
            return;
        }

        var input = new KnowledgeBaseCategoryMenuItemInput
        {
            DisplayName = displayName?.Trim() ?? string.Empty,
            Slug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim()
        };
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true))
        {
            throw new AbpValidationException(results.Select(result =>
            {
                var isSlug = result.MemberNames.Contains(nameof(KnowledgeBaseCategoryMenuItemInput.Slug));
                var value = isSlug ? input.Slug : input.DisplayName;
                var max = isSlug ? KnowledgeBaseConsts.MaxCategorySlugLength : KnowledgeBaseConsts.MaxCategoryNameLength;
                if (string.IsNullOrEmpty(value) || value.Length <= max)
                {
                    return result;
                }

                var key = isSlug ? "KnowledgeBase:CategorySlugTooLong" : "KnowledgeBase:CategoryNameTooLong";
                return new ValidationResult(_localizer[key, max], result.MemberNames);
            }).ToList());
        }

        KnowledgeBaseCategoryLimits.Ensure(input.DisplayName, input.Slug);
    }
}
