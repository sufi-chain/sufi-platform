using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class MessageTemplateEditorTests
{
    [Fact]
    public void Content_edit_updates_character_count()
    {
        var draft = new MessageTemplateDraft();
        draft.Load("سلام");
        draft.OnEditorValueChanged("سلام");

        draft.OnEditorValueChanged("سلام!");

        draft.CharacterCount.ShouldBe("سلام!".Length);
        draft.IsDirty.ShouldBeTrue();
    }

    [Fact]
    public void Unsaved_content_prompts_before_leave()
    {
        var draft = new MessageTemplateDraft();
        draft.Load("hello");
        draft.OnEditorValueChanged("hello");
        draft.ShouldPromptBeforeLeave.ShouldBeFalse();

        draft.OnEditorValueChanged("hello there");

        draft.ShouldPromptBeforeLeave.ShouldBeTrue();
    }

    [Fact]
    public void Save_then_leave_does_not_prompt()
    {
        var draft = new MessageTemplateDraft();
        draft.Load("hello");
        draft.OnEditorValueChanged("hello");
        draft.OnEditorValueChanged("hello there");
        draft.MarkSaved();

        draft.ShouldPromptBeforeLeave.ShouldBeFalse();
    }

    [Fact]
    public void Preview_toolbar_button_is_live()
    {
        var razor = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplateEditor.razor"));
        var live = System.Text.RegularExpressions.Regex.Replace(
            razor,
            @"@\*.*?\*@",
            string.Empty,
            System.Text.RegularExpressions.RegexOptions.Singleline);
        live.ShouldContain("OnClick=\"@OpenPreviewDialogAsync\"");
        live.ShouldContain("L[\"PreviewTemplate\"]");
        live.ShouldContain("<TemplatePreviewDialog");
        live.ShouldContain("OnRefresh=\"@RefreshPreviewAsync\"");
    }

    [Fact]
    public void Opening_preview_uses_the_existing_dialog_path()
    {
        var code = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplateEditor.razor.cs"));
        var open = code.IndexOf("private async Task OpenPreviewDialogAsync()", StringComparison.Ordinal);
        open.ShouldBeGreaterThanOrEqualTo(0);
        var body = code[open..];
        body.IndexOf("await RefreshPreviewAsync()", StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0);
        body.IndexOf("_showPreviewDialog = true", StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0);
        code.ShouldContain("PreviewAsync");
    }

    [Fact]
    public void Create_save_confirms_then_opens_the_edit_route()
    {
        var code = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplateEditor.razor.cs"));
        var saveAt = code.IndexOf("private async Task SaveAsync()", StringComparison.Ordinal);
        saveAt.ShouldBeGreaterThanOrEqualTo(0);
        var customizeAt = code.IndexOf("private async Task CustomizeAsync()", saveAt, StringComparison.Ordinal);
        var save = code[saveAt..customizeAt];
        save.ShouldContain("_leavingAfterCreate = true");
        save.ShouldContain("L[\"Message:TemplateCreated\"]");
        save.ShouldContain("/edit");
        save.ShouldContain("UpdateAsync");
        save.IndexOf("_persistedTemplateId = created.Id", StringComparison.Ordinal)
            .ShouldBeLessThan(save.IndexOf("_leavingAfterCreate = true", StringComparison.Ordinal));

        var dirtyAt = code.IndexOf("private bool IsDirty", StringComparison.Ordinal);
        code[dirtyAt..].ShouldContain("!_leavingAfterCreate");
        code.ShouldContain("_loadedTemplateId != TemplateId");

        var razor = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplateEditor.razor"));
        razor.ShouldContain("_bodyEditorReady && IsHtmlCodeEditor");
        razor.ShouldContain("else if (_bodyEditorReady)");
    }

    [Fact]
    public void Session_context_summary_is_localized()
    {
        var code = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplateEditor.razor.cs"));
        code.ShouldContain("TemplateEditor:TransientContext");
        code.ShouldContain("TemplateEditor:SessionContext");
        code.ShouldContain("TemplateEditor:SessionContextWithTokens");
        code.ShouldNotContain("Transient context:");
        code.ShouldNotContain("Session context:");

        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(FindRepoFile(
                "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared", "Localization", "SufiCom", culture + ".json"));
            json.ShouldContain("\"TemplateEditor:TransientContext\"");
            json.ShouldContain("\"TemplateEditor:SessionContext\"");
            json.ShouldContain("\"TemplateEditor:SessionContextWithTokens\"");
        }

        var fa = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared", "Localization", "SufiCom", "fa.json"));
        fa.ShouldContain("\"TemplateEditor:SessionContext\": \"زمینهٔ گفت\u200cوگو: {0} پیام\"");
        fa.ShouldContain("\"TemplateEditor:SessionContextWithTokens\": \"زمینهٔ گفت\u200cوگو: {0} پیام · {1} نشانه\"");
        fa.ShouldNotContain("پرامپت");
    }

    [Fact]
    public void Delete_refreshes_the_list()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageTemplates.razor.cs"));
        var delete = source.IndexOf("DeleteTemplateAsync", StringComparison.Ordinal);
        delete.ShouldBeGreaterThanOrEqualTo(0);
        var body = source[delete..];
        var load = body.IndexOf("LoadTemplatesPageAsync", StringComparison.Ordinal);
        var refresh = body.IndexOf("RefreshGridAsync", StringComparison.Ordinal);
        load.ShouldBeGreaterThanOrEqualTo(0);
        refresh.ShouldBeGreaterThan(load);
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var nested = Path.Combine(new[] { dir.FullName, "modules", "suficom" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
