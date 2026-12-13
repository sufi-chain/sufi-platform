using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public;

public class CmsPageSettingsDirtyTests
{
    [Fact]
    public void MetaPanel_EditExcerpt_Close_AsksBeforeDiscard()
    {
        CmsPageMetaDirty.IsDirty("Title", "typed", null, "slug", null, null, null, false, "Title", "stored", null, "slug", null, null, null, false)
            .ShouldBeTrue();
        var panel = File.ReadAllText(Find("Components/Editor/CmsPageMetaPanel.razor.cs"));
        panel.ShouldContain("CmsMeta:DiscardConfirm");
        panel.ShouldContain("if (IsDirty && !await Message.ConfirmAsync");
    }

    [Fact]
    public void MetaPanel_BreadcrumbToggle_IsDirty()
    {
        CmsPageMetaDirty.IsDirty(
                "Title", "stored", null, "slug", null, null, null, false,
                "Title", "stored", null, "slug", null, null, null, false,
                showBreadcrumb: true)
            .ShouldBeTrue();
    }

    [Fact]
    public void MetaPanel_NoEdits_Close_ClosesWithoutPrompt()
    {
        CmsPageMetaDirty.IsDirty("Title", "stored", null, "slug", null, null, null, false, "Title", "stored", null, "slug", null, null, null, false)
            .ShouldBeFalse();
    }

    [Fact]
    public void MetaPanel_Dirty_RaisesDirtyChanged()
    {
        var panel = File.ReadAllText(Find("Components/Editor/CmsPageMetaPanel.razor.cs"));
        panel.ShouldContain("DirtyChanged.InvokeAsync(IsDirty)");
        File.ReadAllText(Find("Pages/CmsPageEditorPage.razor")).ShouldContain("DirtyChanged=\"@OnMetaDirtyAsync\"");
    }

    [Fact]
    public void EditorHeader_MetaPanelDirty_ShowsUnsaved()
    {
        File.ReadAllText(Find("Pages/CmsPageEditorPage.razor.cs")).ShouldContain("_metaDirty && State == SaveState.Saved");
    }

    [Fact]
    public void Editor_Back_WithPendingAutosave_FlushesBeforeNavigate()
    {
        var editor = File.ReadAllText(Find("Pages/CmsPageEditorPage.razor.cs"));
        var method = editor[editor.IndexOf("BackToListAsync", StringComparison.Ordinal)..];
        method.IndexOf("FlushAutosaveAsync", StringComparison.Ordinal).ShouldBeLessThan(method.IndexOf("NavigateTo", StringComparison.Ordinal));
    }

    [Fact]
    public void Editor_Back_SaveFails_AsksBeforeLeaving()
    {
        var editor = File.ReadAllText(Find("Pages/CmsPageEditorPage.razor.cs"));
        editor.ShouldContain("State == SaveState.Failed && !await Message.ConfirmAsync(L[\"CmsEditor:LeaveConfirm\"])");
        File.ReadAllText(Find("Pages/CmsPageEditorPage.razor")).ShouldContain("ConfirmExternalNavigation=\"@LeaveLocked\"");
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Blazor", relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
