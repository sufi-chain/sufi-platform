using SufiChain.SufiPlatform.Settings.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.Branding.Blazor.Menus;

/// <summary>
/// The Settings link stays on the settings-page permission. Branding is a section
/// of that page, not a second permission the rail requires.
/// </summary>
public class BrandingMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var administration = context.Menu.GetAdministration();
        var settingsItem = administration?.Items.FirstOrDefault(x => x.Name == SettingsMenuNames.GroupName);
        if (settingsItem == null)
        {
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }
}
