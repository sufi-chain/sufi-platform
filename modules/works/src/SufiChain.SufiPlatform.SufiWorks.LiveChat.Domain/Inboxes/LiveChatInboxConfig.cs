using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Project-scoped LiveChat inbox configuration. A <see cref="ProjectId"/> is required —
/// a project owns its inboxes. Managed in the unified Project Settings · LiveChat tab.
/// Stores anonymous/AI policy, the default AI workspace, widget CORS origins, the opaque
/// embed token, optional limit-override clamps (never relax beyond tenant tier), and the
/// handoff strategy consumed by the Phase 5 orchestrator.
/// </summary>
public class LiveChatInboxConfig : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    /// <summary>Required: which <c>HelpDeskProject</c> owns this inbox.</summary>
    public Guid ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public string Slug { get; protected set; } = string.Empty;

    public bool IsActive { get; protected set; }

    /// <summary>Allow anonymous visitors on this inbox (strictest guard tier applies).</summary>
    public bool AllowAnonymous { get; protected set; }

    /// <summary>
    /// When true, anonymous visitors without an invitation must submit CRM contact
    /// fields (name/surname/phone) before messaging.
    /// </summary>
    public bool RequireContactBeforeChat { get; protected set; }

    /// <summary>AI handoff enabled for this inbox. Required true when <see cref="InitialHandoffMode"/> is <see cref="LiveChatInitialHandoffMode.StartWithAi"/> or operator→AI handoff is allowed.</summary>
    public bool AiEnabled { get; protected set; }

    /// <summary>Optional inbox-level hooshvare override. When null, project <see cref="HelpDeskAiWorkspacePurpose.LiveChat"/> assignment is used.</summary>
    public Guid? DefaultAiHooshvareId { get; protected set; }

    /// <summary>
    /// Exact http(s) origins that may frame the visitor chat and call the visitor API.
    /// Empty means this host only. See <see cref="LiveChatEmbedOriginPolicy"/>.
    /// </summary>
    public virtual List<string> AllowedOrigins { get; protected set; } = new();

    /// <summary>Opaque token the widget presents to resolve this inbox. Rotatable.</summary>
    public string EmbedToken { get; protected set; } = string.Empty;

    // ---- Limit-override clamps (never relax beyond tenant tier) ----

    /// <summary>Max AI replies per session override; null = inherit tenant tier.</summary>
    public int? MaxAiRepliesPerSession { get; protected set; }

    /// <summary>Max AI tokens per session override; null = inherit tenant tier.</summary>
    public int? MaxAiTokensPerSession { get; protected set; }

    /// <summary>Max attachment bytes per session override; null = inherit tenant tier.</summary>
    public long? MaxAttachmentBytesPerSession { get; protected set; }

    // ---- Handoff strategy (Phase 5 orchestrator consumption) ----

    public LiveChatInitialHandoffMode InitialHandoffMode { get; protected set; } = LiveChatInitialHandoffMode.StartWithQueue;

    public bool AllowOperatorToAiHandoff { get; protected set; } = true;

    public bool AllowAiToOperatorHandoff { get; protected set; } = true;

    public bool AllowCreateTicket { get; protected set; } = true;

    public bool AutoCreateTicketOnClose { get; protected set; } = false;

    /// <summary>Brandable third-party embed chrome (launcher / panel shell).</summary>
    public virtual LiveChatWidgetOptions WidgetOptions { get; protected set; } = LiveChatWidgetOptions.CreateDefault();

    /// <summary>
    /// SufiForms definition used as this inbox's pre-chat intake.
    /// Null means no intake form is selected. The contact form is that SufiForms form, not a separate LiveChat model.
    /// </summary>
    public Guid? IntakeFormDefinitionId { get; protected set; }

    /// <summary>When true, the visitor is offered a language step before the intake form. Default is off.</summary>
    public bool LanguageStepEnabled { get; protected set; }

    /// <summary>Culture codes offered to visitors. Empty means no language list is configured.</summary>
    public virtual List<string> OfferedLanguages { get; protected set; } = new();

    protected LiveChatInboxConfig()
    {
    }

    public LiveChatInboxConfig(
        Guid id,
        Guid projectId,
        string name,
        string slug,
        bool allowAnonymous,
        bool aiEnabled,
        Guid? tenantId = null,
        Guid? defaultAiHooshvareId = null,
        string? embedToken = null)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = EnsureProject(projectId);
        SetName(name);
        SetSlug(slug);
        AllowAnonymous = allowAnonymous;
        SetAiPolicy(aiEnabled, defaultAiHooshvareId);
        EmbedToken = string.IsNullOrWhiteSpace(embedToken) ? GenerateEmbedToken() : embedToken.Trim();
        ApplyDefaults();
        EnsureAiConsistency();
    }

    protected static Guid EnsureProject(Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                .WithData("Reason", "ProjectId is required");
        }

        return projectId;
    }

    protected virtual void ApplyDefaults()
    {
        IsActive = true;
        RequireContactBeforeChat = true;
        InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue;
        // Operator → AI is only valid while AI is on. Leaving it true made
        // Create throw AiNotConfigured before the caller could set the handoff.
        AllowOperatorToAiHandoff = AiEnabled;
        AllowAiToOperatorHandoff = true;
        AllowCreateTicket = true;
        AutoCreateTicketOnClose = false;
        WidgetOptions = LiveChatWidgetOptions.CreateDefault();
        IntakeFormDefinitionId = null;
        LanguageStepEnabled = false;
        OfferedLanguages = new List<string>();
    }

    /// <summary>
    /// Stores the inbox intake form and the visitor language list.
    /// A null form and a disabled language step leave the inbox as it is today.
    /// </summary>
    public virtual void SetIntake(Guid? intakeFormDefinitionId, bool languageStepEnabled, IEnumerable<string>? offeredLanguages)
    {
        IntakeFormDefinitionId = intakeFormDefinitionId is null || intakeFormDefinitionId == Guid.Empty
            ? null
            : intakeFormDefinitionId;
        LanguageStepEnabled = languageStepEnabled;
        OfferedLanguages = NormalizeLanguages(offeredLanguages);
    }

    protected virtual List<string> NormalizeLanguages(IEnumerable<string>? offeredLanguages)
    {
        var languages = (offeredLanguages ?? Array.Empty<string>())
            .Where(language => !string.IsNullOrWhiteSpace(language))
            .Select(language => language.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(LiveChatConsts.MaxOfferedLanguagesCount)
            .ToList();

        foreach (var language in languages)
        {
            if (language.Length > LiveChatConsts.MaxOfferedLanguageLength)
            {
                throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                    .WithData("Reason", "Language code too long")
                    .WithData("MaxLen", LiveChatConsts.MaxOfferedLanguageLength);
            }
        }

        return languages;
    }

    public virtual void SetWidgetOptions(LiveChatWidgetOptions? options)
    {
        var source = options ?? LiveChatWidgetOptions.CreateDefault();
        WidgetOptions = NormalizeWidgetOptions(source);
    }

    protected virtual LiveChatWidgetOptions NormalizeWidgetOptions(LiveChatWidgetOptions source)
    {
        var options = source.Clone();
        options.OffsetX = Math.Clamp(options.OffsetX, 0, 200);
        options.OffsetY = Math.Clamp(options.OffsetY, 0, 200);
        options.ZIndex = Math.Clamp(options.ZIndex, 1, 2_147_483_647);
        options.LauncherSizePx = Math.Clamp(options.LauncherSizePx, 40, 96);
        options.PanelWidthPx = Math.Clamp(options.PanelWidthPx, 280, 640);
        options.PanelHeightPx = Math.Clamp(options.PanelHeightPx, 360, 900);
        options.PanelBorderRadiusPx = Math.Clamp(options.PanelBorderRadiusPx, 0, 32);
        options.PrimaryColor = TruncateOrDefault(options.PrimaryColor, LiveChatConsts.MaxWidgetColorLength, "#0067A5");
        options.TextColor = TruncateOrDefault(options.TextColor, LiveChatConsts.MaxWidgetColorLength, "#FFFFFF");
        options.LauncherIconEmoji = TruncateOrDefault(options.LauncherIconEmoji, LiveChatConsts.MaxWidgetEmojiLength, "💬");
        options.LauncherLabel = TruncateOrDefault(options.LauncherLabel, LiveChatConsts.MaxWidgetLabelLength, "Chat");
        options.HeaderTitle = TruncateOrDefault(options.HeaderTitle, LiveChatConsts.MaxWidgetHeaderTitleLength, "Support");
        options.LauncherIconUrl = TruncateOrEmpty(options.LauncherIconUrl, LiveChatConsts.MaxWidgetIconUrlLength);
        options.StarterText = TruncateOrEmpty(options.StarterText, LiveChatConsts.MaxWidgetStarterTextLength);
        options.ContactFormTitle = TruncateOrEmpty(options.ContactFormTitle, LiveChatConsts.MaxContactFormTitleLength);
        options.ContactFormHint = TruncateOrEmpty(options.ContactFormHint, LiveChatConsts.MaxContactFormHintLength);
        options.FontFamily = TruncateOrEmpty(options.FontFamily, LiveChatConsts.MaxWidgetFontFamilyLength);
        options.CustomCss = TruncateOrEmpty(options.CustomCss, LiveChatConsts.MaxWidgetCustomCssLength);
        if (!Enum.IsDefined(typeof(LiveChatWidgetPosition), options.Position))
        {
            options.Position = LiveChatWidgetPosition.BottomRight;
        }

        return options;
    }

    protected static string TruncateOrDefault(string? value, int maxLength, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    protected static string TruncateOrEmpty(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), LiveChatConsts.MaxInboxNameLength);
    }

    public virtual void SetSlug(string slug)
    {
        Slug = Check.NotNullOrWhiteSpace(slug, nameof(slug), LiveChatConsts.MaxInboxSlugLength);
    }

    public static string? TrySlugFromName(string? name) => LiveChatInboxSlug.TryFromName(name);

    public virtual void Activate() => IsActive = true;

    public virtual void Deactivate() => IsActive = false;

    public virtual void SetAnonymousPolicy(bool allowAnonymous)
    {
        AllowAnonymous = allowAnonymous;
    }

    public virtual void SetRequireContactBeforeChat(bool requireContactBeforeChat)
    {
        RequireContactBeforeChat = requireContactBeforeChat;
    }

    public virtual void SetAiPolicy(bool aiEnabled, Guid? defaultAiHooshvareId)
    {
        AiEnabled = aiEnabled;
        DefaultAiHooshvareId = defaultAiHooshvareId is null || defaultAiHooshvareId == Guid.Empty
            ? null
            : defaultAiHooshvareId;
        if (!AiEnabled)
        {
            var normalized = NormalizeDisabledAi(InitialHandoffMode, AllowOperatorToAiHandoff);
            InitialHandoffMode = normalized.Mode;
            AllowOperatorToAiHandoff = normalized.AllowOperatorToAiHandoff;
        }

        EnsureAiConsistency();
    }

    /// <summary>
    /// Sets the handoff strategy. Enforces invariants:
    /// <see cref="InitialHandoffMode"/> = <see cref="LiveChatInitialHandoffMode.StartWithAi"/>
    /// and <see cref="AllowOperatorToAiHandoff"/> both require <see cref="AiEnabled"/>.
    /// </summary>
    public virtual void SetHandoffStrategy(
        LiveChatInitialHandoffMode initialHandoffMode,
        bool allowOperatorToAiHandoff,
        bool allowAiToOperatorHandoff,
        bool allowCreateTicket,
        bool autoCreateTicketOnClose)
    {
        InitialHandoffMode = initialHandoffMode;
        AllowOperatorToAiHandoff = allowOperatorToAiHandoff;
        AllowAiToOperatorHandoff = allowAiToOperatorHandoff;
        AllowCreateTicket = allowCreateTicket;
        AutoCreateTicketOnClose = autoCreateTicketOnClose;
        EnsureAiConsistency();
    }

    /// <summary>
    /// Sets limit-override clamps. Callers (app services) must validate against the
    /// tenant tier before calling — the inbox only stores the chosen value and never
    /// relaxes a value an external guard has already rejected.
    /// </summary>
    public virtual void SetLimitOverrides(int? maxAiRepliesPerSession, int? maxAiTokensPerSession, long? maxAttachmentBytesPerSession)
    {
        if (maxAiRepliesPerSession is < 0)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound).WithData("Reason", "MaxAiRepliesPerSession must be non-negative");
        }

        if (maxAiTokensPerSession is < 0)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound).WithData("Reason", "MaxAiTokensPerSession must be non-negative");
        }

        if (maxAttachmentBytesPerSession is < 0)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound).WithData("Reason", "MaxAttachmentBytesPerSession must be non-negative");
        }

        MaxAiRepliesPerSession = maxAiRepliesPerSession;
        MaxAiTokensPerSession = maxAiTokensPerSession;
        MaxAttachmentBytesPerSession = maxAttachmentBytesPerSession;
    }

    /// <summary>
    /// Sets the CORS allowlist. A bare host is stored as https://host.
    /// A value that is not an exact HTTP(S) origin is rejected.
    /// </summary>
    public virtual void SetAllowedOrigins(IEnumerable<string> origins)
    {
        var normalized = new List<string>();
        foreach (var candidate in origins)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (normalized.Count >= LiveChatConsts.MaxAllowedOriginsCount)
            {
                break;
            }

            var origin = LiveChatEmbedOriginPolicy.NormalizeAllowedOriginForSave(candidate);
            if (origin == null)
            {
                throw new BusinessException(LiveChatErrorCodes.AllowedOriginInvalid);
            }

            if (origin.Length > LiveChatConsts.MaxAllowedOriginLength)
            {
                throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                    .WithData("Reason", "Origin too long")
                    .WithData("MaxLen", LiveChatConsts.MaxAllowedOriginLength);
            }

            if (!normalized.Contains(origin, StringComparer.OrdinalIgnoreCase))
            {
                normalized.Add(origin);
            }
        }

        AllowedOrigins = normalized;
    }

    /// <summary>
    /// True when <paramref name="origin"/> is in the list. An empty list matches nothing.
    /// Host-only access is decided by <see cref="LiveChatEmbedOriginPolicy"/>, which still
    /// allows the request host when this list is empty.
    /// </summary>
    public virtual bool IsOriginAllowed(string origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return false;
        }

        return AllowedOrigins.Contains(origin.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Rotates the opaque embed token.</summary>
    public virtual void RotateEmbedToken()
    {
        EmbedToken = GenerateEmbedToken();
    }

    protected virtual string GenerateEmbedToken()
    {
        // Opaque, URL-safe, 32 bytes. Hosts may replace this generator.
        var bytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    /// <summary>
    /// Turns off AI handoff when the inbox itself has AI disabled, so create and
    /// update can succeed without an AI workspace.
    /// </summary>
    public static (LiveChatInitialHandoffMode Mode, bool AllowOperatorToAiHandoff) NormalizeDisabledAi(
        LiveChatInitialHandoffMode mode,
        bool allowOperatorToAiHandoff)
    {
        if (mode == LiveChatInitialHandoffMode.StartWithAi)
        {
            mode = LiveChatInitialHandoffMode.StartWithQueue;
        }

        return (mode, false);
    }

    /// <summary>AI consistency invariants (per Phase 3.1b).</summary>
    protected virtual void EnsureAiConsistency()
    {
        if (InitialHandoffMode == LiveChatInitialHandoffMode.StartWithAi && !AiEnabled)
        {
            throw new BusinessException(LiveChatErrorCodes.AiNotConfigured)
                .WithData("Reason", "InitialHandoffMode StartWithAi requires AiEnabled");
        }

        if (AllowOperatorToAiHandoff && !AiEnabled)
        {
            throw new BusinessException(LiveChatErrorCodes.AiNotConfigured)
                .WithData("Reason", "AllowOperatorToAiHandoff requires AiEnabled");
        }
    }
}
