namespace SufiChain.SufiPlatform.SufiCom.Settings;

public static class SufiComSettingNames
{
    public static class SmsChannel
    {
        public const string Enabled = "SufiCom.Channel.Sms.Enabled";
        public const string ProviderCode = "SufiCom.Channel.Sms.ProviderCode";

        public static string Setting(string key) => $"SufiCom.Channel.Sms.Setting.{key}";
    }

    public static class VoiceChannel
    {
        public const string Enabled = "SufiCom.Channel.Voice.Enabled";
        public const string ProviderCode = "SufiCom.Channel.Voice.ProviderCode";

        public static string Setting(string key) => $"SufiCom.Channel.Voice.Setting.{key}";
    }

    public static class EmailChannel
    {
        public const string Enabled = "SufiCom.Channel.Email.Enabled";
        public const string InboundEnabled = "SufiCom.Channel.Email.InboundEnabled";

        // Default outbound is platform SMTP (UsePlatformSmtp=true). Optional per-channel SMTP when false (COM-14).
        public const string UsePlatformSmtp = "SufiCom.Channel.Email.UsePlatformSmtp";
        public const string DefaultFromAddress = "SufiCom.Channel.Email.DefaultFromAddress";
        public const string ReplyToAddress = "SufiCom.Channel.Email.ReplyToAddress";
        public const string InboundProtocol = "SufiCom.Channel.Email.InboundProtocol";
        public const string InboundHost = "SufiCom.Channel.Email.InboundHost";
        public const string InboundPort = "SufiCom.Channel.Email.InboundPort";
        public const string InboundUseSsl = "SufiCom.Channel.Email.InboundUseSsl";
        public const string InboundUserName = "SufiCom.Channel.Email.InboundUserName";
        public const string InboundPassword = "SufiCom.Channel.Email.InboundPassword";
        public const string SmtpHost = "SufiCom.Channel.Email.SmtpHost";
        public const string SmtpPort = "SufiCom.Channel.Email.SmtpPort";
        public const string SmtpUseSsl = "SufiCom.Channel.Email.SmtpUseSsl";
        public const string SmtpUserName = "SufiCom.Channel.Email.SmtpUserName";
        public const string SmtpPassword = "SufiCom.Channel.Email.SmtpPassword";
    }

    /// <summary>
    /// Separate HelpDesk ticket mailbox (own IMAP/POP3 + optional SMTP). Distinct from chat EmailChannel.
    /// </summary>
    public static class TicketEmailChannel
    {
        public const string Enabled = "SufiCom.Channel.TicketEmail.Enabled";
        public const string InboundEnabled = "SufiCom.Channel.TicketEmail.InboundEnabled";
        public const string UsePlatformSmtp = "SufiCom.Channel.TicketEmail.UsePlatformSmtp";
        public const string DefaultFromAddress = "SufiCom.Channel.TicketEmail.DefaultFromAddress";
        public const string ReplyToAddress = "SufiCom.Channel.TicketEmail.ReplyToAddress";
        public const string ProjectId = "SufiCom.Channel.TicketEmail.ProjectId";
        public const string InboundProtocol = "SufiCom.Channel.TicketEmail.InboundProtocol";
        public const string InboundHost = "SufiCom.Channel.TicketEmail.InboundHost";
        public const string InboundPort = "SufiCom.Channel.TicketEmail.InboundPort";
        public const string InboundUseSsl = "SufiCom.Channel.TicketEmail.InboundUseSsl";
        public const string InboundUserName = "SufiCom.Channel.TicketEmail.InboundUserName";
        public const string InboundPassword = "SufiCom.Channel.TicketEmail.InboundPassword";
        public const string SmtpHost = "SufiCom.Channel.TicketEmail.SmtpHost";
        public const string SmtpPort = "SufiCom.Channel.TicketEmail.SmtpPort";
        public const string SmtpUseSsl = "SufiCom.Channel.TicketEmail.SmtpUseSsl";
        public const string SmtpUserName = "SufiCom.Channel.TicketEmail.SmtpUserName";
        public const string SmtpPassword = "SufiCom.Channel.TicketEmail.SmtpPassword";
    }
}
