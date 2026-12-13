using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>
/// Points site settings at the seeded public Default menu when no menu has been chosen yet.
/// Leaves a saved menu id alone.
/// </summary>
public class CmsDefaultNavigationMenuSelector : ITransientDependency
{
    protected ISiteSettingsRepository SiteSettingsRepository { get; }
    protected IMenuRepository MenuRepository { get; }

    public CmsDefaultNavigationMenuSelector(
        ISiteSettingsRepository siteSettingsRepository,
        IMenuRepository menuRepository)
    {
        SiteSettingsRepository = siteSettingsRepository;
        MenuRepository = menuRepository;
    }

    public virtual async Task<bool> SelectWhenUnsetAsync(Guid? tenantId)
    {
        var settings = await SiteSettingsRepository.FindCurrentAsync();
        if (settings == null || settings.NavigationMenuId != null)
        {
            return false;
        }

        var menu = await MenuRepository.FindByNameAsync(
            CMSConsts.DefaultNavigationMenuContextType,
            null,
            CMSConsts.DefaultNavigationMenuName,
            tenantId,
            includeDetails: false);
        if (menu == null)
        {
            return false;
        }

        settings.SetLayout(settings.HeaderPartialId, settings.FooterPartialId, menu.Id);
        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        return true;
    }
}
