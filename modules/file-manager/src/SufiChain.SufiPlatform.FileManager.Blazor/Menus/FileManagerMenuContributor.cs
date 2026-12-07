using SufiChain.SufiPlatform.FileManager.Features;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.FileManager.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Menus;

/// <summary>
/// Menu contributor for FileManager module.
/// Items declare RequireFeatures so the open page can say the feature is off.
/// The menu stays visible either way.
/// </summary>
public class FileManagerMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            ConfigureMainMenu(context);
        }

        return Task.CompletedTask;
    }

    private static void ConfigureMainMenu(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<SufiFileManagerResource>();
        var administration = context.Menu.GetAdministration();

        var fileManagerMenu = new ApplicationMenuItem(
            FileManagerMenus.GroupName,
            l["Menu:SufiFileManager"],
            icon: "folder-open",
            order: 55)
        {
            IsCollapsed = false
        }.RequireFeatures(SufiFileManagerFeatures.Enable);
        context.Menu.AddItem(fileManagerMenu);

        var setup = new ApplicationMenuItem(
            FileManagerMenus.GroupName + ".Setup",
            l["Menu:SufiFileManager"],
            icon: "folder-open",
            order: 10)
        {
            IsCollapsed = false
        }.RequireFeatures(SufiFileManagerFeatures.Enable);
        administration.AddItem(setup);

        fileManagerMenu.AddItem(
            new ApplicationMenuItem(
                FileManagerMenus.FileStats,
                l["Menu:FileStats"],
                url: "/panel/file-manager/stats",
                icon: "chart-bar",
                order: 1
            ).RequirePermissions(FileManagerPermissions.FileItems.Default)
             .RequireFeatures(SufiFileManagerFeatures.Enable, SufiFileManagerFeatures.FileItems));

        fileManagerMenu.AddItem(
            new ApplicationMenuItem(
                FileManagerMenus.AssetManager,
                l["Menu:AssetManager"],
                url: "/panel/file-manager/assets",
                icon: "folder-tree",
                order: 2
            ).RequirePermissions(FileManagerPermissions.FileItems.Default)
             .RequireFeatures(SufiFileManagerFeatures.Enable, SufiFileManagerFeatures.FileItems));

        setup.AddItem(
            new ApplicationMenuItem(
                FileManagerMenus.FileStructures,
                l["Menu:FileStructures"],
                url: "/panel/admin/file-manager/structures",
                icon: "layers",
                order: 1
            ).RequirePermissions(FileManagerPermissions.FileStructures.Default)
             .RequireFeatures(SufiFileManagerFeatures.Enable, SufiFileManagerFeatures.FileStructures));

        fileManagerMenu.AddItem(
            new ApplicationMenuItem(
                FileManagerMenus.ArchivedFiles,
                l["Menu:ArchivedFiles"],
                url: "/panel/file-manager/archived",
                icon: "archive",
                order: 4
            ).RequirePermissions(FileManagerPermissions.FileItems.Default)
             .RequireFeatures(
                 SufiFileManagerFeatures.Enable,
                 SufiFileManagerFeatures.FileItems,
                 SufiFileManagerFeatures.Archiving));

        setup.AddItem(
            new ApplicationMenuItem(
                FileManagerMenus.FolderAccess,
                l["Menu:FolderAccess"],
                url: "/panel/admin/file-manager/access",
                icon: "shield",
                order: 2
            ).RequirePermissions(FileManagerPermissions.FileItems.Update)
             .RequireFeatures(SufiFileManagerFeatures.Enable, SufiFileManagerFeatures.FileItems));
    }
}
