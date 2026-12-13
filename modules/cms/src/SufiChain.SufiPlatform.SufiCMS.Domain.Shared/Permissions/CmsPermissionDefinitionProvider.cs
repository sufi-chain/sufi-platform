using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Localization;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiCMS.Permissions;

public class CMSPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(CMSPermissions.GroupName, L("Permission:SufiCMS"));

        var pages = group.AddPermission(CMSPermissions.Pages.Default, L("Permission:SufiCMS.Pages"));
        pages.AddChild(CMSPermissions.Pages.Create, L("Permission:SufiCMS.Pages.Create"));
        pages.AddChild(CMSPermissions.Pages.Edit, L("Permission:SufiCMS.Pages.Edit"));
        pages.AddChild(CMSPermissions.Pages.Delete, L("Permission:SufiCMS.Pages.Delete"));
        pages.AddChild(CMSPermissions.Pages.Publish, L("Permission:SufiCMS.Pages.Publish"));
        pages.AddChild(CMSPermissions.Pages.EditScripts, L("Permission:SufiCMS.Pages.EditScripts"));
        pages.AddChild(CMSPermissions.Pages.Review, L("Permission:SufiCMS.Pages.Review"));

        var site = group.AddPermission(CMSPermissions.SiteSettings.Default, L("Permission:SufiCMS.SiteSettings"));
        site.AddChild(CMSPermissions.SiteSettings.EditDesignSystem, L("Permission:SufiCMS.SiteSettings.EditDesignSystem"));

        var media = group.AddPermission(CMSPermissions.Media.Default, L("Permission:SufiCMS.Media"));
        media.AddChild(CMSPermissions.Media.Upload, L("Permission:SufiCMS.Media.Upload"));
        media.AddChild(CMSPermissions.Media.Generate, L("Permission:SufiCMS.Media.Generate"));

        group.AddPermission(CMSPermissions.Webhooks.Default, L("Permission:SufiCMS.Webhooks"));
        group.AddPermission(CMSPermissions.SiteTransfer.Default, L("Permission:SufiCMS.SiteTransfer"));

        var seo = group.AddPermission(CMSPermissions.Seo.Default, L("Permission:SufiCMS.Seo"));
        seo.AddChild(CMSPermissions.Seo.ManageRedirects, L("Permission:SufiCMS.Seo.ManageRedirects"));
        seo.AddChild(CMSPermissions.Seo.ManageRobots, L("Permission:SufiCMS.Seo.ManageRobots"));

        group.AddPermission(CMSPermissions.Analytics.Default, L("Permission:SufiCMS.Analytics"));

        var engagement = group.AddPermission(CMSPermissions.Engagement.Default, L("Permission:SufiCMS.Engagement"));
        engagement.AddChild(CMSPermissions.Engagement.Moderate, L("Permission:SufiCMS.Engagement.Moderate"));

        group.AddPermission(CMSPermissions.Settings.Manage, L("Permission:SufiCMS.Settings"));
        group.AddPermission(CMSPermissions.Delivery.Read, L("Permission:SufiCMS.Delivery.Read"));
    }

    private static LocalizableString L(string name) => LocalizableString.Create<SufiCMSResource>(name);
}
