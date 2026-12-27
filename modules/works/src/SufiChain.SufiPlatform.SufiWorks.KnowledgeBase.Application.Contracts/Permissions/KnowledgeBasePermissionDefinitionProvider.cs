using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;

public class KnowledgeBasePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(KnowledgeBasePermissions.GroupName, L("Permission:SufiWorks.KnowledgeBase"));

        // sufi-chain#490: KB is only reachable while the KnowledgeBase edition feature is on.
        // The feature state checker is attached to every permission in the group (parent and
        // children) because ABP evaluates a child permission on its own, not through its parent.
        // With the checker in place IPermissionChecker reads each permission as not granted when
        // the feature is off, which prunes the menu items and Blazor pages that require it and
        // refuses the [Authorize]-guarded app-service / HTTP API calls.
        var articles = group.AddPermission(KnowledgeBasePermissions.Articles.Default, L("Permission:SufiWorks.KnowledgeBase.Articles"))
            .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Create, L("Permission:SufiWorks.KnowledgeBase.Articles.Create")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Edit, L("Permission:SufiWorks.KnowledgeBase.Articles.Edit")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Delete, L("Permission:SufiWorks.KnowledgeBase.Articles.Delete")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Publish, L("Permission:SufiWorks.KnowledgeBase.Articles.Publish")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.ViewHistory, L("Permission:SufiWorks.KnowledgeBase.Articles.ViewHistory")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Restore, L("Permission:SufiWorks.KnowledgeBase.Articles.Restore")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.Index, L("Permission:SufiWorks.KnowledgeBase.Articles.Index")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.AiModerator, L("Permission:SufiWorks.KnowledgeBase.Articles.AiModerator")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.ManageAttachments, L("Permission:SufiWorks.KnowledgeBase.Articles.ManageAttachments")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        articles.AddChild(KnowledgeBasePermissions.Articles.ImportFiles, L("Permission:SufiWorks.KnowledgeBase.Articles.ImportFiles")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);

        var projects = group.AddPermission(KnowledgeBasePermissions.Projects.Default, L("Permission:SufiWorks.KnowledgeBase.Projects"))
            .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
        projects.AddChild(KnowledgeBasePermissions.Projects.ManageStorage, L("Permission:SufiWorks.KnowledgeBase.Projects.ManageStorage")).RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<KnowledgeBaseResource>(name);
    }
}
