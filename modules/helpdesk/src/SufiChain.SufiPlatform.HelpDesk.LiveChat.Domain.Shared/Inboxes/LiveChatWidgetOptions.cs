namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Brandable chrome for the third-party embed script (launcher + panel shell).
/// PrimaryColor/TextColor also brand the conversation UI inside the iframe (#464 scope 6).
/// </summary>
public class LiveChatWidgetOptions
{
    public LiveChatWidgetPosition Position { get; set; } = LiveChatWidgetPosition.BottomRight;

    public int OffsetX { get; set; } = 20;

    public int OffsetY { get; set; } = 20;

    public int ZIndex { get; set; } = 999999;

    public string PrimaryColor { get; set; } = "#0067A5";

    public string TextColor { get; set; } = "#FFFFFF";

    public int LauncherSizePx { get; set; } = 56;

    public string LauncherIconUrl { get; set; } = string.Empty;

    public string LauncherIconEmoji { get; set; } = "💬";

    public bool ShowLauncherLabel { get; set; }

    public string LauncherLabel { get; set; } = "Chat";

    public int PanelWidthPx { get; set; } = 380;

    public int PanelHeightPx { get; set; } = 580;

    public int PanelBorderRadiusPx { get; set; } = 16;

    public string HeaderTitle { get; set; } = "Support";

    public string StarterText { get; set; } = string.Empty;

    /// <summary>
    /// Trimmed plain text capped at <see cref="LiveChatConsts.MaxWidgetStarterTextLength"/>.
    /// Whitespace becomes null so the widget does not render an empty welcome.
    /// </summary>
    public static string? NormalizeStarterText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= LiveChatConsts.MaxWidgetStarterTextLength
            ? trimmed
            : trimmed[..LiveChatConsts.MaxWidgetStarterTextLength];
    }

    /// <summary>Visitor contact-gate heading. Empty uses localization default.</summary>
    public string ContactFormTitle { get; set; } = string.Empty;

    /// <summary>Visitor contact-gate hint. Empty uses localization default.</summary>
    public string ContactFormHint { get; set; } = string.Empty;

    /// <summary>
    /// Visitor composer emoji picker. Null inherits the bound hooshvare composer toolbar.
    /// </summary>
    public bool? AllowComposerEmoji { get; set; }

    /// <summary>Visitor composer voice recording. Null inherits the bound hooshvare.</summary>
    public bool? AllowComposerAudio { get; set; }

    /// <summary>Visitor composer file attachments. Null inherits the bound hooshvare.</summary>
    public bool? AllowComposerAttachment { get; set; }

    /// <summary>Visitor composer hooshvare model selector. Null inherits <c>AllowUserModelSelection</c>.</summary>
    public bool? AllowComposerModelSelector { get; set; }

    /// <summary>Visitor composer context-usage toolbar. Null inherits the bound hooshvare.</summary>
    public bool? AllowComposerContext { get; set; }

    /// <summary>Ask the visitor for a 1–5 rating and an optional comment after the session closes. Off by default.</summary>
    public bool PostCloseRatingEnabled { get; set; }

    public string FontFamily { get; set; } = string.Empty;

    public string CustomCss { get; set; } = string.Empty;

    public static LiveChatWidgetOptions CreateDefault() => new();

    public LiveChatWidgetOptions Clone()
    {
        return new LiveChatWidgetOptions
        {
            Position = Position,
            OffsetX = OffsetX,
            OffsetY = OffsetY,
            ZIndex = ZIndex,
            PrimaryColor = PrimaryColor,
            TextColor = TextColor,
            LauncherSizePx = LauncherSizePx,
            LauncherIconUrl = LauncherIconUrl,
            LauncherIconEmoji = LauncherIconEmoji,
            ShowLauncherLabel = ShowLauncherLabel,
            LauncherLabel = LauncherLabel,
            PanelWidthPx = PanelWidthPx,
            PanelHeightPx = PanelHeightPx,
            PanelBorderRadiusPx = PanelBorderRadiusPx,
            HeaderTitle = HeaderTitle,
            StarterText = StarterText,
            ContactFormTitle = ContactFormTitle,
            ContactFormHint = ContactFormHint,
            AllowComposerEmoji = AllowComposerEmoji,
            AllowComposerAudio = AllowComposerAudio,
            AllowComposerAttachment = AllowComposerAttachment,
            AllowComposerModelSelector = AllowComposerModelSelector,
            AllowComposerContext = AllowComposerContext,
            PostCloseRatingEnabled = PostCloseRatingEnabled,
            FontFamily = FontFamily,
            CustomCss = CustomCss
        };
    }
}
