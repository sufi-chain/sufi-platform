using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Menus.Caching;
using SufiChain.SufiPlatform.Menus.Features;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.Menus.Menus;

[RequiresFeature(SufiMenusFeatures.Enable, SufiMenusFeatures.PublicMenus)]
[AllowAnonymous]
public class PublicMenuAppService : SufiApplicationService, IPublicMenuAppService
{
    private readonly IMenuRepository _menuRepository;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly MenuBusinessLocalizationService _businessLocalization;
    private readonly MenuLabelLocalization _labels;
    private readonly IDistributedCache<MenuTreeCacheItem> _treeCache;
    private readonly IPermissionChecker? _permissionChecker;
    private readonly PublicMenuAnonymousAccess _anonymousAccess;

    public PublicMenuAppService(
        IMenuRepository menuRepository,
        IMenuItemRepository menuItemRepository,
        MenuBusinessLocalizationService businessLocalization,
        MenuLabelLocalization labels,
        IDistributedCache<MenuTreeCacheItem> treeCache,
        IEnumerable<IPublicMenuContextVisibility>? contextVisibility = null,
        IPermissionChecker? permissionChecker = null)
    {
        _menuRepository = menuRepository;
        _menuItemRepository = menuItemRepository;
        _businessLocalization = businessLocalization;
        _labels = labels;
        _treeCache = treeCache;
        _permissionChecker = permissionChecker;
        _anonymousAccess = new PublicMenuAnonymousAccess(contextVisibility);
    }

    public virtual async Task<List<PublicMenuItemTreeDto>> GetTreeAsync(string contextType, Guid? contextId, string menuName)
    {
        if (!await _anonymousAccess.AllowsAsync(contextType, contextId))
        {
            return [];
        }

        var tree = await LoadTreeAsync(contextType, contextId, menuName);
        return PublicMenuPresentation.ToTree(tree, await GrantedPermissionsAsync(tree));
    }

    protected virtual async Task<List<MenuItemTreeDto>> LoadTreeAsync(string contextType, Guid? contextId, string menuName)
    {
        var cacheKey = MenuTreeCacheItem.CreatePublicTreeCacheKey(contextType, contextId, menuName);
        var cached = await _treeCache.GetOrAddAsync(cacheKey, async () =>
        {
            var menu = await _menuRepository.FindByNameAsync(contextType, contextId, menuName, CurrentTenant.Id, includeDetails: false);
            if (menu == null || !menu.IsActive)
            {
                return new MenuTreeCacheItem();
            }

            var items = (await _menuItemRepository.GetTreeItemsAsync(menu.Id, CurrentTenant.Id))
                .Where(IncludeInSharedPublicCache)
                .ToList();

            return new MenuTreeCacheItem { Tree = BuildTree(items, null) };
        });

        return await LocalizeTreeAsync(cached.Tree, contextType);
    }

    public virtual async Task<List<PublicMenuItemTreeDto>?> GetTreeByIdAsync(Guid menuId)
    {
        var menu = await _menuRepository.FindAsync(menuId);
        if (menu == null || !menu.IsActive)
        {
            return null;
        }

        if (!await _anonymousAccess.AllowsAsync(menu.ContextType, menu.ContextId))
        {
            return null;
        }

        return await GetTreeAsync(menu.ContextType, menu.ContextId, menu.Name);
    }

    public virtual async Task<PublicMenuItemDto?> FindItemBySlugAsync(string contextType, Guid? contextId, string menuName, string slug)
    {
        if (!await _anonymousAccess.AllowsAsync(contextType, contextId))
        {
            return null;
        }

        var item = await LoadItemBySlugAsync(contextType, contextId, menuName, slug);
        var granted = item == null
            ? null
            : await GrantedPermissionsAsync([new MenuItemTreeDto { PermissionName = item.PermissionName }]);
        return PublicMenuPresentation.ToItem(item, granted);
    }

    protected virtual async Task<MenuItemDto?> LoadItemBySlugAsync(string contextType, Guid? contextId, string menuName, string slug)
    {
        var cacheKey = MenuTreeCacheItem.CreatePublicItemCacheKey(contextType, contextId, menuName, slug);
        var cached = await _treeCache.GetOrAddAsync(cacheKey, async () =>
        {
            var menu = await _menuRepository.FindByNameAsync(contextType, contextId, menuName, CurrentTenant.Id, includeDetails: false);
            if (menu == null || !menu.IsActive)
            {
                return new MenuTreeCacheItem();
            }

            var item = await _menuItemRepository.FindBySlugAsync(menu.Id, slug, CurrentTenant.Id, includeDetails: false);
            if (item == null || !IncludeInSharedPublicCache(item))
            {
                return new MenuTreeCacheItem();
            }

            return new MenuTreeCacheItem { Item = item.ToDto() };
        });

        if (cached.Item == null)
        {
            return null;
        }

        var localized = await LocalizeItemAsync(cached.Item, contextType);
        return string.IsNullOrWhiteSpace(localized.DisplayName) ? null : localized;
    }

    internal static bool IncludeInSharedPublicCache(MenuItem? item) =>
        item != null && item.IsActive && item.IsVisible;

    protected virtual bool IsCallerAuthenticated() =>
        _permissionChecker != null && LazyServiceProvider != null && CurrentUser.IsAuthenticated;

    protected virtual async Task<ISet<string>?> GrantedPermissionsAsync(IEnumerable<MenuItemTreeDto> tree)
    {
        if (!IsCallerAuthenticated() || _permissionChecker == null)
        {
            return null;
        }

        var granted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in PublicMenuPresentation.PermissionNames(tree))
        {
            if (await _permissionChecker.IsGrantedAsync(name))
            {
                granted.Add(name);
            }
        }

        return granted;
    }

    protected virtual List<MenuItemTreeDto> BuildTree(List<MenuItem> items, Guid? parentId) =>
        items
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.DisplayName)
            .Select(x =>
            {
                var dto = x.ToTreeDto();
                dto.Children = BuildTree(items, x.Id);
                return dto;
            })
            .ToList();

    protected virtual async Task<List<MenuItemTreeDto>> LocalizeTreeAsync(List<MenuItemTreeDto> items, string contextType)
    {
        var defaultCulture = await _labels.GetDefaultCultureAsync();
        var requestedCulture = CultureInfo.CurrentUICulture.Name;
        return LocalizeTree(items, contextType, requestedCulture, defaultCulture);
    }

    protected virtual async Task<MenuItemDto> LocalizeItemAsync(MenuItemDto item, string contextType)
    {
        var defaultCulture = await _labels.GetDefaultCultureAsync();
        var requestedCulture = CultureInfo.CurrentUICulture.Name;
        return LocalizeItem(item, contextType, requestedCulture, defaultCulture);
    }

    protected virtual List<MenuItemTreeDto> LocalizeTree(
        List<MenuItemTreeDto> items,
        string contextType,
        string requestedCulture,
        string defaultCulture)
    {
        var localized = new List<MenuItemTreeDto>(items.Count);
        foreach (var item in items)
        {
            var copy = CopyTreeItem(item);
            copy.DisplayName = _businessLocalization.ResolveMenuItemDisplayName(
                item.DisplayName,
                contextType,
                item.Name,
                requestedCulture,
                defaultCulture);
            copy.DisplayNames = null;
            copy.DisplayNameBases = null;
            if (string.IsNullOrWhiteSpace(copy.DisplayName))
            {
                continue;
            }

            copy.Children = LocalizeTree(item.Children, contextType, requestedCulture, defaultCulture);
            localized.Add(copy);
        }

        return localized;
    }

    protected virtual MenuItemDto LocalizeItem(
        MenuItemDto item,
        string contextType,
        string requestedCulture,
        string defaultCulture)
    {
        var copy = CopyItem(item);
        copy.DisplayName = _businessLocalization.ResolveMenuItemDisplayName(
            item.DisplayName,
            contextType,
            item.Name,
            requestedCulture,
            defaultCulture);
        copy.DisplayNames = null;
        copy.DisplayNameBases = null;
        return copy;
    }

    private static MenuItemTreeDto CopyTreeItem(MenuItemTreeDto source)
    {
        var copy = new MenuItemTreeDto();
        CopyItem(source, copy);
        return copy;
    }

    private static MenuItemDto CopyItem(MenuItemDto source)
    {
        var copy = new MenuItemDto();
        CopyItem(source, copy);
        return copy;
    }

    internal static void CopyItem(MenuItemDto source, MenuItemDto target)
    {
        target.Id = source.Id;
        target.TenantId = source.TenantId;
        target.MenuId = source.MenuId;
        target.ParentId = source.ParentId;
        target.Name = source.Name;
        target.DisplayName = source.DisplayName;
        target.DisplayNames = CopyMap(source.DisplayNames);
        target.DisplayNameBases = CopyMap(source.DisplayNameBases);
        target.Slug = source.Slug;
        target.Description = source.Description;
        target.DisplayOrder = source.DisplayOrder;
        target.Kind = source.Kind;
        target.DisplayType = source.DisplayType;
        target.Url = source.Url;
        target.CultureUrls = CopyMap(source.CultureUrls);
        target.LinkTarget = source.LinkTarget;
        target.TargetType = source.TargetType;
        target.TargetId = source.TargetId;
        target.Icon = source.Icon;
        target.CssClass = source.CssClass;
        target.PermissionName = source.PermissionName;
        target.ComponentName = source.ComponentName;
        target.IsActive = source.IsActive;
        target.IsVisible = source.IsVisible;
        target.CreationTime = source.CreationTime;
        target.CreatorId = source.CreatorId;
        target.LastModificationTime = source.LastModificationTime;
        target.LastModifierId = source.LastModifierId;
        target.IsDeleted = source.IsDeleted;
        target.DeleterId = source.DeleterId;
        target.DeletionTime = source.DeletionTime;
    }

    private static Dictionary<string, string>? CopyMap(Dictionary<string, string>? source) =>
        source == null
            ? null
            : new Dictionary<string, string>(source, StringComparer.OrdinalIgnoreCase);
}
