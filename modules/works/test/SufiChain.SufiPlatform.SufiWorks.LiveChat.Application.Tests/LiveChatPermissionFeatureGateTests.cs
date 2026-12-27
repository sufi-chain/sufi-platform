using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Xunit;
using AbpPermissionDefinition = Volo.Abp.Authorization.Permissions.PermissionDefinition;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

/// <summary>
/// sufi-chain#490: every LiveChat permission carries the <c>HelpDesk.LiveChat</c> feature state checker.
/// With the feature off (edition or tenant override) ABP reads each permission as not granted, so the
/// live chat menu entries hide, the pages fall to the 403 access-denied page, and the
/// <c>[Authorize]</c>-guarded app-service and HTTP API calls are refused.
/// </summary>
public class LiveChatPermissionFeatureGateTests
{
    [Fact]
    public void Every_permission_in_the_group_requires_the_live_chat_feature()
    {
        var context = new PermissionDefinitionContext(
            new ServiceCollection().BuildServiceProvider());

        new LiveChatPermissionDefinitionProvider().Define(context);

        var permissions = context.Groups
            .SelectMany(group => group.Value.GetPermissionsWithChildren())
            .ToList();

        permissions.ShouldNotBeEmpty();
        foreach (var permission in permissions)
        {
            FeatureNames(permission).ShouldContain(
                HelpDeskFeatures.Names.LiveChat,
                $"{permission.Name} must require {HelpDeskFeatures.Names.LiveChat}");
        }
    }

    private static string[] FeatureNames(AbpPermissionDefinition state)
    {
        return state.StateCheckers
            .OfType<RequireFeaturesSimpleBatchStateChecker<AbpPermissionDefinition>>()
            .Select(checker => checker.GetModelOrNull(state))
            .Where(model => model != null)
            .SelectMany(model => model!.FeatureNames)
            .ToArray();
    }
}
