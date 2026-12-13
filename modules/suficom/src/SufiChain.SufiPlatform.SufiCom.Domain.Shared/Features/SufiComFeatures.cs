namespace SufiChain.SufiPlatform.SufiCom.Features;

/// <summary>
/// Communication Pro edition feature names.
/// </summary>
public static class SufiComFeatures
{
    public const string GroupName = "SufiCom";

    public static class Names
    {
        public const string Enable = GroupName + ".Enable";

        public const string Sms = GroupName + ".Sms";

        public const string Voice = GroupName + ".Voice";

        /// <summary>
        /// Gate for voice provider configuration UI and settings API.
        /// On by default so admins can configure providers independently of voice sending.
        /// </summary>
        public const string VoiceChannel = GroupName + ".Voice.Channel";

        /// <summary>
        /// Opt-in gate for ETO-driven email delivery via the pro Communication module.
        /// Off by default so hosts keep using framework <c>IEmailSender</c> directly
        /// until they opt into the event-driven email path.
        /// </summary>
        public const string EmailEnable = GroupName + ".Email.Enable";

        public const string EmailChannel = GroupName + ".Email.Channel";

        /// <summary>
        /// Gate for Telegram user-account connections and the Telegram bot connector.
        /// Off by default. Calls stay direct unless the deployment configures a ForeignHost relay.
        /// </summary>
        public const string TelegramChannel = GroupName + ".Telegram.Channel";

        public const string TelegramStrictFirstContact = GroupName + ".Telegram.StrictFirstContact";

        public const string Templates = GroupName + ".Templates";

        public const string Logs = GroupName + ".Logs";

        public const string Inbox = GroupName + ".Inbox";

        /// <summary>
        /// Named business channels. Off unless a plan turns the feature on.
        /// </summary>
        public const string Channels = GroupName + ".Channels";
    }

    public static class Usage
    {
        public const string MaxSmsPerMonth = GroupName + ".Usage.MaxSmsPerMonth";
        public const string MaxEmailPerMonth = GroupName + ".Usage.MaxEmailPerMonth";
        public const string MaxVoicePerMonth = GroupName + ".Usage.MaxVoicePerMonth";
    }


        /// <summary>
        /// When enabled, the per-connection rate limiter treats every outbound to a session
        /// with no inbound history as a first contact and enforces the daily cap strictly
        /// (no override). Off by default.
        /// </summary>
        public const string TelegramStrictFirstContact = GroupName + ".Telegram.StrictFirstContact";

}
