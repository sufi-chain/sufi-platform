using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Channels.Outbound;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class EmailChannelConnector : IChannelConnector, ISingletonDependency
{
    protected IEmailChannelConnectorSettingsReader SettingsReader { get; }
    protected EmailSmtpSender SmtpSender { get; }
    protected ITemplateRenderer TemplateRenderer { get; }
    protected ICurrentUser CurrentUser { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public EmailChannelConnector(
        IEmailChannelConnectorSettingsReader settingsReader,
        EmailSmtpSender smtpSender,
        ITemplateRenderer templateRenderer,
        ICurrentUser currentUser,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingsReader = settingsReader;
        SmtpSender = smtpSender;
        TemplateRenderer = templateRenderer;
        CurrentUser = currentUser;
        Localizer = localizer;
    }

    public string Name => ChannelNames.Email;

    public ChannelOrigin ChannelOrigin => ChannelOrigin.Email;

    public ConversationKind DefaultConversationKind => ConversationKind.Email;

    public virtual async Task<DispatchOutboundChannelMessageResult> DispatchOutboundAsync(
        DispatchOutboundChannelMessageInput input,
        CancellationToken cancellationToken = default)
    {
        var settings = await SettingsReader.GetAsync(cancellationToken);
        if (!settings.IsOutboundConfigured)
        {
            return new DispatchOutboundChannelMessageResult
            {
                Succeeded = false,
                FailureReason = "Email connector outbound settings are not configured."
            };
        }

        var sessionMetadata = input.SessionConnectorMetadata;
        var recipient = sessionMetadata.ExternalParticipantAddress;
        if (recipient.IsNullOrWhiteSpace())
        {
            return new DispatchOutboundChannelMessageResult
            {
                Succeeded = false,
                FailureReason = "Email connector session is missing the external participant address."
            };
        }

        var model = ChatEmailReplyContent.Create(
            CurrentUser.Name ?? CurrentUser.UserName,
            input.Body,
            input.SessionTitle,
            input.SessionId,
            Localizer["EmailReply:Support"],
            Localizer["EmailReply:Conversation"]);
        var body = await TemplateRenderer.RenderAsync(EmailTemplateNames.Reply, model);
        var html = ChatEmailReplyContent.ToHtml(body);

        var subject = ChatEmailReplyContent.Subject(input.SessionTitle, Localizer["EmailReply:SupportRequest"]);
        var references = ChatEmailReplyContent.References(
            input.ExternalThreadId ?? sessionMetadata.ExternalThreadId,
            input.ReplyToExternalMessageId);
        var externalMessageId = await SmtpSender.SendAsync(
            settings,
            recipient,
            subject,
            body,
            settings.ReplyToAddress,
            input.ReplyToExternalMessageId,
            references,
            fromDisplayName: ResolveFromDisplayName(),
            htmlBody: html,
            cancellationToken: cancellationToken);

        return new DispatchOutboundChannelMessageResult
        {
            Succeeded = true,
            ExternalMessageId = externalMessageId
        };
    }

    protected virtual string? ResolveFromDisplayName()
    {
        LocalizedString label = Localizer["EmailSender:DisplayName"];
        return label.ResourceNotFound ? null : label.Value;
    }

}
