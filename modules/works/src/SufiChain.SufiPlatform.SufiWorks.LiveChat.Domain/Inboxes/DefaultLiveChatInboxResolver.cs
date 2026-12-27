using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Default <see cref="ILiveChatInboxResolver"/>. Loads a <see cref="LiveChatInboxConfig"/>
/// via its repository and projects it to a policy snapshot. Active inboxes only — a
/// deactivated inbox resolves to <c>null</c> so the widget/handoff boundary treats it as gone.
/// </summary>
public class DefaultLiveChatInboxResolver : ILiveChatInboxResolver, ITransientDependency
{
    protected ILiveChatInboxConfigRepository InboxConfigRepository { get; }

    public DefaultLiveChatInboxResolver(ILiveChatInboxConfigRepository inboxConfigRepository)
    {
        InboxConfigRepository = inboxConfigRepository;
    }

    public virtual async Task<LiveChatInboxPolicy?> FindByEmbedTokenAsync(string embedToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(embedToken))
        {
            return null;
        }

        var inbox = await InboxConfigRepository.FindByEmbedTokenAsync(embedToken.Trim(), includeDetails: false, cancellationToken);
        return ToPolicy(inbox);
    }

    public virtual async Task<LiveChatInboxPolicy?> FindByIdAsync(Guid inboxId, CancellationToken cancellationToken = default)
    {
        if (inboxId == Guid.Empty)
        {
            return null;
        }

        var inbox = await InboxConfigRepository.FindAsync(inboxId, cancellationToken: cancellationToken);
        return ToPolicy(inbox);
    }

    protected static LiveChatInboxPolicy? ToPolicy(LiveChatInboxConfig? inbox)
    {
        if (inbox == null || !inbox.IsActive)
        {
            return null;
        }

        return new LiveChatInboxPolicy
        {
            InboxId = inbox.Id,
            ProjectId = inbox.ProjectId,
            TenantId = inbox.TenantId,
            AllowAnonymous = inbox.AllowAnonymous,
            RequireContactBeforeChat = inbox.RequireContactBeforeChat,
            ContactFormTitle = inbox.WidgetOptions?.ContactFormTitle,
            ContactFormHint = inbox.WidgetOptions?.ContactFormHint,
            StarterText = LiveChatWidgetOptions.NormalizeStarterText(inbox.WidgetOptions?.StarterText),
            AiEnabled = inbox.AiEnabled,
            DefaultAiHooshvareId = inbox.DefaultAiHooshvareId,
            AiWorkspaceId = null,
            AiWorkspaceDisplayName = null,
            InitialHandoffMode = inbox.InitialHandoffMode,
            AllowOperatorToAiHandoff = inbox.AllowOperatorToAiHandoff,
            AllowAiToOperatorHandoff = inbox.AllowAiToOperatorHandoff,
            AllowCreateTicket = inbox.AllowCreateTicket,
            AutoCreateTicketOnClose = inbox.AutoCreateTicketOnClose,
            PostCloseRatingEnabled = inbox.WidgetOptions?.PostCloseRatingEnabled ?? true,
            AllowedOrigins = inbox.AllowedOrigins,
            AllowComposerEmoji = inbox.WidgetOptions?.AllowComposerEmoji ?? true,
            AllowComposerAudio = inbox.WidgetOptions?.AllowComposerAudio ?? false,
            AllowComposerAttachment = inbox.WidgetOptions?.AllowComposerAttachment ?? false,
            AllowComposerModelSelector = inbox.WidgetOptions?.AllowComposerModelSelector ?? false,
            AllowComposerContext = inbox.WidgetOptions?.AllowComposerContext ?? false,
            PrimaryColor = LiveChatBrandColor.Normalize(inbox.WidgetOptions?.PrimaryColor),
            TextColor = LiveChatBrandColor.Normalize(inbox.WidgetOptions?.TextColor),
            IntakeFormDefinitionId = inbox.IntakeFormDefinitionId,
            LanguageStepEnabled = inbox.LanguageStepEnabled,
            OfferedLanguages = inbox.OfferedLanguages
        };
    }
}
