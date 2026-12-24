using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Application-layer inbox resolver that enriches policy snapshots with the effective AI
/// workspace resolved through <see cref="Ai.ILiveChatInboxAiBindingResolver"/>.
/// Composer toolbar flags inherit from the bound hooshvare and accept per-inbox overrides.
/// </summary>
public class LiveChatInboxResolver : ILiveChatInboxResolver, ITransientDependency
{
    private readonly ILiveChatInboxConfigRepository _inboxConfigRepository;
    private readonly Ai.ILiveChatInboxAiBindingResolver _aiBindingResolver;
    private readonly IHooshvareDefinitionRepository? _hooshvareDefinitionRepository;

    public LiveChatInboxResolver(
        ILiveChatInboxConfigRepository inboxConfigRepository,
        Ai.ILiveChatInboxAiBindingResolver aiBindingResolver,
        IHooshvareDefinitionRepository hooshvareDefinitionRepository)
    {
        _inboxConfigRepository = inboxConfigRepository;
        _aiBindingResolver = aiBindingResolver;
        _hooshvareDefinitionRepository = hooshvareDefinitionRepository;
    }

    public LiveChatInboxResolver(
        ILiveChatInboxConfigRepository inboxConfigRepository,
        Ai.ILiveChatInboxAiBindingResolver aiBindingResolver,
        IServiceProvider serviceProvider)
    {
        _inboxConfigRepository = inboxConfigRepository;
        _aiBindingResolver = aiBindingResolver;
        _hooshvareDefinitionRepository = serviceProvider.GetService<IHooshvareDefinitionRepository>();
    }

    public virtual async Task<LiveChatInboxPolicy?> FindByEmbedTokenAsync(string embedToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(embedToken))
        {
            return null;
        }

        var inbox = await _inboxConfigRepository.FindByEmbedTokenAsync(embedToken.Trim(), includeDetails: false, cancellationToken);
        return await ToPolicyAsync(inbox, cancellationToken);
    }

    public virtual async Task<LiveChatInboxPolicy?> FindByIdAsync(Guid inboxId, CancellationToken cancellationToken = default)
    {
        if (inboxId == Guid.Empty)
        {
            return null;
        }

        var inbox = await _inboxConfigRepository.FindAsync(inboxId, cancellationToken: cancellationToken);
        return await ToPolicyAsync(inbox, cancellationToken);
    }

    protected virtual async Task<LiveChatInboxPolicy?> ToPolicyAsync(
        LiveChatInboxConfig? inbox,
        CancellationToken cancellationToken)
    {
        if (inbox == null || !inbox.IsActive)
        {
            return null;
        }

        var binding = await _aiBindingResolver.ResolveAsync(
            inbox.ProjectId,
            inbox.DefaultAiHooshvareId,
            cancellationToken);
        var toolbar = await ResolveComposerToolbarAsync(binding.HooshvareId, cancellationToken);
        var resolved = HooshvareComposerToolbarOptions.Resolve(
            toolbar.Options,
            inbox.WidgetOptions?.AllowComposerEmoji,
            inbox.WidgetOptions?.AllowComposerAudio,
            inbox.WidgetOptions?.AllowComposerAttachment,
            inbox.WidgetOptions?.AllowComposerModelSelector,
            inbox.WidgetOptions?.AllowComposerContext);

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
            AiWorkspaceId = binding.IsReady ? binding.WorkspaceId : null,
            AiWorkspaceDisplayName = binding.IsReady ? binding.WorkspaceName : null,
            InitialHandoffMode = inbox.InitialHandoffMode,
            AllowOperatorToAiHandoff = inbox.AllowOperatorToAiHandoff,
            AllowAiToOperatorHandoff = inbox.AllowAiToOperatorHandoff,
            AllowCreateTicket = inbox.AllowCreateTicket,
            AutoCreateTicketOnClose = inbox.AutoCreateTicketOnClose,
            PostCloseRatingEnabled = inbox.WidgetOptions?.PostCloseRatingEnabled ?? true,
            AllowedOrigins = inbox.AllowedOrigins,
            AllowComposerEmoji = resolved.AllowEmoji,
            AllowComposerAudio = resolved.AllowAudio,
            AllowComposerAttachment = resolved.AllowAttachment,
            AllowComposerModelSelector = resolved.AllowModelSelector,
            AllowComposerContext = resolved.AllowContext,
            PrimaryColor = LiveChatBrandColor.Normalize(inbox.WidgetOptions?.PrimaryColor),
            TextColor = LiveChatBrandColor.Normalize(inbox.WidgetOptions?.TextColor),
            HooshvareKey = toolbar.HooshvareKey,
            ShortcutPromptsJson = toolbar.ShortcutPromptsJson,
            IntakeFormDefinitionId = inbox.IntakeFormDefinitionId,
            LanguageStepEnabled = inbox.LanguageStepEnabled,
            OfferedLanguages = inbox.OfferedLanguages
        };
    }

    protected virtual async Task<ResolvedComposerToolbar> ResolveComposerToolbarAsync(
        Guid? hooshvareId,
        CancellationToken cancellationToken)
    {
        if (hooshvareId is not Guid id || id == Guid.Empty || _hooshvareDefinitionRepository == null)
        {
            return ResolvedComposerToolbar.Empty;
        }

        var hooshvare = await _hooshvareDefinitionRepository.FindAsync(id, cancellationToken: cancellationToken);
        if (hooshvare == null)
        {
            return ResolvedComposerToolbar.Empty;
        }

        return new ResolvedComposerToolbar(
            HooshvareComposerToolbarOptions.FromRuntime(
                hooshvare.RuntimeOptions,
                hooshvare.AllowUserModelSelection),
            hooshvare.Key,
            hooshvare.ShortcutPromptsJson);
    }

    protected readonly record struct ResolvedComposerToolbar(
        HooshvareComposerToolbarOptions Options,
        string? HooshvareKey,
        string? ShortcutPromptsJson)
    {
        public static ResolvedComposerToolbar Empty { get; } = new(HooshvareComposerToolbarOptions.Default, null, null);
    }
}
