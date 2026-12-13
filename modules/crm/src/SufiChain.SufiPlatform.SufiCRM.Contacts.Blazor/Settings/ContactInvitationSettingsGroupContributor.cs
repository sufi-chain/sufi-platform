using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;

/// <summary>
/// Moves the contact-invitation dialog onto the shared settings page.
/// Visibility reuses the existing send-invitation permission.
/// </summary>
public class ContactInvitationSettingsGroupContributor : ISettingComponentContributor
{
    public Task ConfigureAsync(SettingComponentCreationContext context)
    {
        var l = context.GetRequiredService<IStringLocalizer<ContactsResource>>();

        context.Groups.Add(new SettingComponentGroup
        {
            Id = ContactInvitationSettingsSection.Id,
            DisplayName = l["InvitationSettings"],
            Description = l["SettingsSection:Invitation:Description"],
            Icon = "user-plus",
            ComponentType = typeof(ContactInvitationSettingsDialog),
            Policy = ContactsPermissions.Contacts.SendInvitation,
            Order = ContactInvitationSettingsSection.Order
        });

        return Task.CompletedTask;
    }

    public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
    {
        var authorizationService = context.GetRequiredService<IAuthorizationService>();
        return await authorizationService.IsGrantedAsync(ContactsPermissions.Contacts.SendInvitation);
    }
}
