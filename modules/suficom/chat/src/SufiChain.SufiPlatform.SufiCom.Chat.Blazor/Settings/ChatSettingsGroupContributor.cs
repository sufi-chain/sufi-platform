using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Settings;

public class ChatSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<ChatResource>>();

        context.Groups.Add(new SettingComponentGroup
        {
            Id = ChatSettingsSection.Id,
            DisplayName = l["SettingsSection:Chat"],
            Description = l["SettingsSection:Chat:Description"],
            Icon = "chat",
            ComponentType = typeof(ChatSettingsPage),
            Policy = ChatPermissions.Settings.Manage,
            Order = ChatSettingsSection.Order
        });

        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        if (!await authorizationService.IsGrantedAsync(ChatPermissions.Settings.Manage))
        {
            return false;
        }

        var features = context.GetRequiredService<IFeatureChecker>();
        return await features.IsEnabledAsync(ChatFeatures.Enable);
    }
}
