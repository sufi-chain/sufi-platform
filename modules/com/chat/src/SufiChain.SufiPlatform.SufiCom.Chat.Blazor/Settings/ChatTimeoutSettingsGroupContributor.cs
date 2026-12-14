using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Settings;

public class ChatTimeoutSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<ChatResource>>();
        context.Groups.Add(new SettingComponentGroup
        {
            Id = "chat-timeouts",
            DisplayName = l["Settings:Chat:Timeouts"],
            Description = l["Settings:Chat:Timeouts:Hint"],
            Icon = "timer",
            ComponentType = typeof(ChatTimeoutSettingsGroup),
            Policy = ChatPermissions.Settings.Timeouts,
            Order = 260
        });
        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        if (!await authorizationService.IsGrantedAsync(ChatPermissions.Settings.Timeouts))
        {
            return false;
        }

        var features = context.GetRequiredService<IFeatureChecker>();
        return await features.IsEnabledAsync(ChatFeatures.Enable);
    }
}
