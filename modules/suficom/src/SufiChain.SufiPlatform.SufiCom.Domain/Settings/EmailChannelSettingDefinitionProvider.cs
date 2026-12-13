using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

public class EmailChannelSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(SufiComSettingNames.EmailChannel.Enabled, "false", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundEnabled, "false", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.UsePlatformSmtp, "true", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.EmailChannel.DefaultFromAddress, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.EmailChannel.ReplyToAddress, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundProtocol, InboundEmailProtocol.None.ToString(), isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundHost, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundPort, "993", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundUseSsl, "true", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundUserName, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.InboundPassword, string.Empty, isVisibleToClients: false, isInherited: false, isEncrypted: true),
            new SettingDefinition(SufiComSettingNames.EmailChannel.SmtpHost, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.SmtpPort, "587", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.SmtpUseSsl, "true", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.SmtpUserName, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.EmailChannel.SmtpPassword, string.Empty, isVisibleToClients: false, isInherited: false, isEncrypted: true),

            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.Enabled, "false", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundEnabled, "false", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.UsePlatformSmtp, "true", isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.DefaultFromAddress, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.ReplyToAddress, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.ProjectId, string.Empty, isVisibleToClients: false, isInherited: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundProtocol, InboundEmailProtocol.None.ToString(), isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundHost, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundPort, "993", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundUseSsl, "true", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundUserName, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.InboundPassword, string.Empty, isVisibleToClients: false, isInherited: false, isEncrypted: true),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.SmtpHost, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.SmtpPort, "587", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.SmtpUseSsl, "true", isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.SmtpUserName, string.Empty, isVisibleToClients: false, isInherited: false),
            new SettingDefinition(SufiComSettingNames.TicketEmailChannel.SmtpPassword, string.Empty, isVisibleToClients: false, isInherited: false, isEncrypted: true));
    }
}
