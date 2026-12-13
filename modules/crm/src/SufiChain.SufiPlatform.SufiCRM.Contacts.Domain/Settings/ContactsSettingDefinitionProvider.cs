using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Templates;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;

public class ContactsSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var l = L;

        // --- Invitation ---
        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.Enabled,
            defaultValue: "true",
            displayName: l("DisplayName:SufiCRM.Contacts.Invitation.Enabled"),
            description: l("Description:SufiCRM.Contacts.Invitation.Enabled"),
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.GenerateShortLink,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.Channels,
            defaultValue: "Email",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.ExpirationDays,
            defaultValue: ContactsConsts.DefaultInvitationExpirationDays.ToString(),
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.TemplateName,
            defaultValue: InvitationChannelTemplatesHelper.DefaultTemplateName,
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.ChannelTemplates,
            defaultValue: string.Empty,
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.AcceptUrlTemplate,
            defaultValue: "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.HelpDeskProjectId,
            defaultValue: string.Empty,
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Invitation.LiveChatInboxId,
            defaultValue: string.Empty,
            isVisibleToClients: true,
            isInherited: true));

        // --- UserSync ---
        context.Add(new SettingDefinition(
            ContactsSettingNames.UserSync.Enabled,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        // --- Onboarding ---
        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.Enabled,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.AllowAnonymous,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.CategoryHooshvareMap,
            defaultValue: "{}",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.OtpRegistrationEnabled,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.RevokeTokenOnCompletion,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.TransferSessionToUser,
            defaultValue: "true",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.DefaultEmailDomain,
            defaultValue: "onboarding.local",
            isVisibleToClients: true,
            isInherited: true));

        context.Add(new SettingDefinition(
            ContactsSettingNames.Onboarding.CredentialsTemplateName,
            defaultValue: ContactsInvitationTemplateDefinitionProvider.OnboardingCredentialsKey,
            isVisibleToClients: true,
            isInherited: true));
    }

    private static ILocalizableString L(string key) => LocalizableString.Create<ContactsResource>(key);
}
