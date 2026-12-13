namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;

public static class ContactsSettingNames
{
    public const string Prefix = "SufiCRM.Contacts";

    public static class Invitation
    {
        private const string SubPrefix = Prefix + ".Invitation";

        public const string Enabled = SubPrefix + ".Enabled";
        public const string GenerateShortLink = SubPrefix + ".GenerateShortLink";
        public const string Channels = SubPrefix + ".Channels";
        public const string ExpirationDays = SubPrefix + ".ExpirationDays";
        public const string TemplateName = SubPrefix + ".TemplateName";
        public const string ChannelTemplates = SubPrefix + ".ChannelTemplates";
        public const string AcceptUrlTemplate = SubPrefix + ".AcceptUrlTemplate";
        public const string HelpDeskProjectId = SubPrefix + ".HelpDeskProjectId";
        public const string LiveChatInboxId = SubPrefix + ".LiveChatInboxId";
    }

    public static class UserSync
    {
        public const string Enabled = Prefix + ".UserSync.Enabled";
    }

    public static class Onboarding
    {
        private const string SubPrefix = Prefix + ".Onboarding";

        public const string Enabled = SubPrefix + ".Enabled";
        public const string AllowAnonymous = SubPrefix + ".AllowAnonymous";
        public const string CategoryHooshvareMap = SubPrefix + ".CategoryHooshvareMap";
        public const string OtpRegistrationEnabled = SubPrefix + ".OtpRegistrationEnabled";
        public const string RevokeTokenOnCompletion = SubPrefix + ".RevokeTokenOnCompletion";
        public const string TransferSessionToUser = SubPrefix + ".TransferSessionToUser";
        public const string DefaultEmailDomain = SubPrefix + ".DefaultEmailDomain";
        public const string CredentialsTemplateName = SubPrefix + ".CredentialsTemplateName";
    }
}
