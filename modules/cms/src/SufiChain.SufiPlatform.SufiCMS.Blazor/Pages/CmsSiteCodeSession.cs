using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Site CSS/JS editors report a dirty flag. Save reads both documents, then updates assets.
/// A failed read keeps Save enabled and does not call the update.
/// </summary>
public sealed class CmsSiteCodeSession
{
    public const string ReadFailedKey = "CmsSite:CodeReadFailed";

    public bool CssDirty { get; private set; }
    public bool JsDirty { get; private set; }
    public bool SaveEnabled { get; private set; }
    public string? ReadErrorKey { get; private set; }
    public string? LastCss { get; private set; }
    public string? LastJs { get; private set; }
    public bool RevisionRecorded { get; private set; }

    public void OnEditorDirty(bool css, bool dirty)
    {
        if (css)
        {
            CssDirty = dirty;
        }
        else
        {
            JsDirty = dirty;
        }

        SaveEnabled = CssDirty || JsDirty;
        if (dirty)
        {
            ReadErrorKey = null;
        }
    }

    public async Task<bool> SaveAsync(
        Func<Task<string>> readCss,
        Func<Task<string>> readJs,
        Func<string, string, Task> updateAssets)
    {
        string css;
        string js;
        try
        {
            css = await readCss();
            js = await readJs();
        }
        catch (Exception)
        {
            ReadErrorKey = ReadFailedKey;
            SaveEnabled = true;
            return false;
        }

        await updateAssets(css, js);
        LastCss = css;
        LastJs = js;
        RevisionRecorded = true;
        CssDirty = false;
        JsDirty = false;
        SaveEnabled = false;
        ReadErrorKey = null;
        return true;
    }

    public async Task<bool> DiscardAsync(Func<Task<bool>> confirm, Func<Task<(string Css, string Js)>> discard)
    {
        if (!await confirm())
        {
            return false;
        }

        var (css, js) = await discard();
        LastCss = css;
        LastJs = js;
        CssDirty = false;
        JsDirty = false;
        SaveEnabled = false;
        ReadErrorKey = null;
        return true;
    }
}
