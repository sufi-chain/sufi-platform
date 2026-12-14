namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>
/// Draft shown in the CMS code dialog.
/// Editors mount only after the current source is copied. An editor created while the drawer is closed
/// starts empty, and a save of that empty text wipes the template (#144, P-20261014-08).
/// An empty echo that arrives before the editor has shown the source is ignored.
/// </summary>
public sealed class CmsCodeDraftBuffer
{
    private string _sourceHtml = string.Empty;
    private string _sourceCss = string.Empty;
    private string _sourceJs = string.Empty;
    private bool _open;
    private bool _sourceCopied;
    private bool _htmlLive;
    private bool _cssLive;
    private bool _jsLive;
    private bool _htmlClearedByUser;

    public string Html { get; private set; } = string.Empty;

    public string Css { get; private set; } = string.Empty;

    public string Js { get; private set; } = string.Empty;

    public string Tab { get; private set; } = "html";

    public int EditorSession { get; private set; }

    public bool MountEditors => _open && _sourceCopied;

    public bool IsDirty =>
        Html != _sourceHtml || Css != _sourceCss || Js != _sourceJs;

    public void Apply(bool open, string? html, string? css, string? js)
    {
        var nextHtml = html ?? string.Empty;
        var nextCss = css ?? string.Empty;
        var nextJs = js ?? string.Empty;
        var sourceChanged = nextHtml != _sourceHtml || nextCss != _sourceCss || nextJs != _sourceJs;
        var opening = open && !_open;

        if (!open)
        {
            _sourceCopied = false;
            _htmlClearedByUser = false;
        }
        else if (opening || sourceChanged || !_sourceCopied)
        {
            // A save writes the editor text back onto the variant. That echo is not a new source,
            // and resetting the live flags would reject a later clear.
            var saveEcho = !opening
                && _sourceCopied
                && nextHtml == Html
                && nextCss == Css
                && nextJs == Js;
            if (!saveEcho)
            {
                var htmlDirty = _htmlLive && Html != _sourceHtml;
                var cssDirty = _cssLive && Css != _sourceCss;
                var jsDirty = _jsLive && Js != _sourceJs;
                if (!htmlDirty)
                {
                    Html = nextHtml;
                    _htmlLive = false;
                    _htmlClearedByUser = false;
                }

                if (!cssDirty)
                {
                    Css = nextCss;
                    _cssLive = false;
                }

                if (!jsDirty)
                {
                    Js = nextJs;
                    _jsLive = false;
                }

                // The editor reads its document at init. A section that arrives while that init
                // is in flight stays invisible unless this instance is replaced.
                if (opening || (htmlDirty == false && nextHtml != _sourceHtml))
                {
                    EditorSession++;
                }
            }

            _sourceCopied = true;
            if (opening)
            {
                Tab = "html";
            }
        }

        _sourceHtml = nextHtml;
        _sourceCss = nextCss;
        _sourceJs = nextJs;
        _open = open;
    }

    public void SetTab(string? tab) => Tab = string.IsNullOrEmpty(tab) ? "html" : tab;

    public bool TryAcceptHtml(string? value)
    {
        var current = Html;
        var accepted = TryAccept(value, current, ref _htmlLive, text => Html = text);
        if (accepted && Html.Length == 0 && current.Length > 0 && _sourceHtml.Length > 0)
        {
            _htmlClearedByUser = true;
        }

        return accepted;
    }

    public bool TryAcceptCss(string? value) => TryAccept(value, Css, ref _cssLive, accepted => Css = accepted);

    public bool TryAcceptJs(string? value) => TryAccept(value, Js, ref _jsLive, accepted => Js = accepted);

    public bool TryCreateSave(bool canEditScripts, string? sourceJs, out CmsCodeValues values)
    {
        if (!MountEditors)
        {
            values = new CmsCodeValues(string.Empty, null, null);
            return false;
        }

        var html = Html;
        if (html.Length == 0 && _sourceHtml.Length > 0 && !_htmlClearedByUser)
        {
            html = _sourceHtml;
        }

        values = new CmsCodeValues(
            html,
            string.IsNullOrWhiteSpace(Css) ? null : Css,
            canEditScripts ? (string.IsNullOrWhiteSpace(Js) ? null : Js) : BlankToNull(sourceJs));
        return true;
    }

    private static bool TryAccept(string? value, string current, ref bool live, Action<string> assign)
    {
        var next = value ?? string.Empty;
        if (!live && next.Length == 0 && current.Length > 0)
        {
            return false;
        }

        if (next.Length > 0)
        {
            live = true;
        }

        assign(next);
        return true;
    }

    private static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
